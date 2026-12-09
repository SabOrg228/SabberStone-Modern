// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using Herald = SabberStoneCore.CardSets.Standard.HeraldMechanics;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// subsystem F: the Colossals the engine still lacked, on top of the appendage spawn of /and
	/// The Herald count of. Replays: a Herald-upgraded limb is created with stats and
	/// TAG_SCRIPT_DATA_NUM_1 multiplied by the Herald level (Hand of Ragnaros 2/1 N=2 → 8/4 N=8; Onyxia's Wing 1/1 N=2 →
	/// 4/4 N=8; Sinestra's Wing 1/1 N=1 → 2/2 N=2 at three Heralds), see <see cref="ScaleLimb"/>.
	/// Also the "after this gains stats" event (<see cref="OnStatsGained"/>, hooked in Generic.AddEnchantmentBlock):
	/// Wickerfang and Dalaran Champion (JAIL_330).
	/// </summary>
	internal static class ColossalCardsGen
	{
		/// <summary>Gigafin: entity id of the Gigafin that holds this devoured minion (SETASIDE of its owner).</summary>
		internal const GameTag DevouredBy = (GameTag)91251;
		/// <summary>Nellie: entity id of the Nellie whose crew this Discovered pirate is (SETASIDE).</summary>
		internal const GameTag CrewOf = (GameTag)91252;

		internal static readonly Dictionary<string, string[]> Limbs = new Dictionary<string, string[]>
		{
			{ "CATA_139", new[] { "CATA_139t", "CATA_139t2", "CATA_139t3", "CATA_139t4" } },
			{ "CATA_150", new[] { "CATA_150t1", "CATA_150t" } },
			{ "CATA_726", new[] { "CATA_726t1", "CATA_726t" } },
			{ "CATA_154", new[] { "CATA_154t", "CATA_154t1" } },
			{ "CATA_155", new[] { "CATA_155t", "CATA_155t1" } },
			{ "TSC_219", new[] { "TSC_219t", "TSC_219t2", "TSC_219t3", "TSC_219t4" } },
			{ "TSC_660", new[] { "TSC_660t" } },
			{ "TSC_962", new[] { "TSC_962t" } }
		};

		/// <summary>Base N of the Herald-upgraded limbs (replay values at Herald level 1).</summary>
		private static readonly Dictionary<string, int> HeraldLimbN = new Dictionary<string, int>
		{
			{ "CATA_150t", 2 }, { "CATA_150t1", 2 }, { "CATA_726t", 2 }, { "CATA_726t1", 2 },
			{ "CATA_154t", 1 }, { "CATA_154t1", 1 }, { "CATA_155t", 2 }, { "CATA_155t1", 2 },
			{ "CATA_151t", 1 }, { "CATA_151t1", 1 }
		};

		/// <summary>Hook (BoardZone.SpawnColossalAppendages) before the limb is summoned: Herald scaling.</summary>
		internal static void ScaleLimb(Controller c, Minion limb)
		{
			if (!HeraldLimbN.TryGetValue(limb.Card.Id, out int n))
			{
				if (limb.Card.Id.StartsWith("TSC_219t"))
					limb[GameTag.TAG_SCRIPT_DATA_NUM_1] = 2;
				return;
			}
			int level = Herald.Level(Herald.Heralds(c));
			limb.AttackDamage = limb.Card.ATK * level;
			limb.BaseHealth = limb.Card.Health * level;
			limb[GameTag.TAG_SCRIPT_DATA_NUM_1] = n * level;
		}

		/// <summary>Hook after the limb is summoned: the wings' "when summoned" effects.</summary>
		internal static void AfterLimbSummoned(Game g, Controller c, Minion limb)
		{
			if (limb.Zone?.Type != Zone.PLAY)
				return;
			int n = limb[GameTag.TAG_SCRIPT_DATA_NUM_1];
			switch (limb.Card.Id)
			{
				case "CATA_151t":
				case "CATA_151t1":
					Generic.AddEnchantmentBlock(g, Cards.FromId("CATA_151te"), limb, c.Hero, n);
					break;
				case "CATA_154t":
				case "CATA_154t1":
				{
					Card spell = M63.RandomCard(g, p => p.Type == CardType.SPELL && p.Class != c.HeroClass &&
						p.Class != CardClass.NEUTRAL && p.Class != CardClass.INVALID);
					IPlayable entity = AddToHand(c, limb, spell);
					if (entity != null)
						Effects.ReduceCost(n).ApplyTo(entity);
					break;
				}
				case "CATA_155t":
				case "CATA_155t1":
				{
					Card minion = M63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == n);
					IPlayable entity = AddToHand(c, limb, minion);
					if (entity != null)
						new Effect(GameTag.CARD_COSTS_HEALTH, EffectOperator.SET, 1).ApplyTo(entity, true);
					break;
				}
			}
		}

		private static IPlayable AddToHand(Controller c, IEntity source, Card card)
		{
			if (card == null || c.HandZone.IsFull)
				return null;
			IPlayable entity = Entity.FromCard(c, card);
			entity[GameTag.DISPLAYED_CREATOR] = source.Id;
			Generic.AddHandPhase.Invoke(c, entity);
			return entity.Zone == c.HandZone ? entity : null;
		}

		private static bool Alive(Controller c, string id) =>
			M74.Row(c).Any(m => m.Card.Id == id && !m.IsSilenced && !m.ToBeDestroyed);

		/// <summary>Sinestra (CATA_154): a spell of another class cast by her controller casts twice.</summary>
		internal static bool SinestraDoubles(Controller c, Spell spell) =>
			spell.Card.Class != CardClass.NEUTRAL && spell.Card.Class != CardClass.INVALID &&
			spell.Card.Class != c.HeroClass && Alive(c, "CATA_154");

		/// <summary>Arisen Onyxia (CATA_155): on her controller's turn, hero damage becomes max Health instead.</summary>
		private static void OnyxiaGuard(Game g, Controller c, IEntity source)
		{
			if (g.CurrentPlayer != c || g.CurrentEventData == null || g.CurrentEventData.EventNumber <= 0)
				return;
			int amount = g.CurrentEventData.EventNumber;
			g.CurrentEventData.EventNumber = 0;
			Generic.AddEnchantmentBlock(g, Cards.FromId("CATA_155e"), (IPlayable)source, c.Hero, amount);
		}

		/// <summary>Cho's/Gall's Arm and the Soldier of Cho'gall: destroy the minion to the right (or, with Cho'gall,
		/// a random minion in the enemy's deck) and gain +N/+N.</summary>
		internal static void ArmDestroy(Game g, Controller c, Minion arm)
		{
			if (arm.Zone != c.BoardZone)
				return;
			if (Alive(c, "CATA_726"))
			{
				List<IPlayable> deckMinions = c.Opponent.DeckZone.Where(p => p is Minion).ToList();
				if (deckMinions.Count == 0)
					return;
				g.OnRandomHappened(deckMinions.Count > 1);
				IPlayable victim = deckMinions[g.Random.Next(deckMinions.Count)];
				IPlayable destroyed = c.Opponent.DeckZone.Remove(victim);
				c.Opponent.GraveyardZone.Add(CeaselessCardsGen.RecordDestroyedCard(g, destroyed));
			}
			else
			{
				int right = arm.ZonePosition + 1;
				if (right >= c.BoardZone.Count)
					return;
				Minion victim = c.BoardZone[right];
				if (victim.Untouchable || victim.ToBeDestroyed)
					return;
				victim.Destroy();
			}
			int n = arm[GameTag.TAG_SCRIPT_DATA_NUM_1];
			Effects.Attack_N(n).ApplyTo(arm);
			Effects.Health_N(n).ApplyTo(arm);
		}

		[ThreadStatic] private static bool _inStatsHook;

		/// <summary>Hook (Generic.AddEnchantmentBlock): an enchantment raised the Attack or Health of a minion.</summary>
		internal static void OnStatsGained(Game g, IPlayable creator, Minion m, int atk, int health)
		{
			if (_inStatsHook || atk <= 0 && health <= 0)
				return;
			_inStatsHook = true;
			try
			{
				// [JAIL_330] Dalaran Champion - After this gains stats, gain an extra +1/+1 (wherever this is).
				if (m.Card.Id == "JAIL_330" && !m.IsSilenced)
					Generic.AddEnchantmentBlock(g, Cards.FromId("JAIL_330e"), m, m, 1, 1);
				// [CATA_139] Wickerfang - After one of Wickerfang's Legs gains stats, this gains them too.
				if (m.Card.Id.StartsWith("CATA_139t") && m.Zone?.Type == Zone.PLAY)
					foreach (Minion fang in M74.Row(m.Controller).Where(x => x.Card.Id == "CATA_139" && !x.IsSilenced).ToList())
						Generic.AddEnchantmentBlock(g, Cards.FromId("CATA_139e"), fang, fang, Math.Max(0, atk), Math.Max(0, health));
			}
			finally
			{
				_inStatsHook = false;
			}
		}

		private static void EatAll(Game g, Controller c, Minion gigafin)
		{
			foreach (Minion victim in M74.Row(c.Opponent).Where(m => !m.Untouchable).ToList())
			{
				Generic.RemoveFromZone(c.Opponent, victim);
				victim[DevouredBy] = gigafin.Id;
				c.Opponent.SetasideZone.Add(victim);
			}
		}

		private static List<Minion> Inside(Controller c, int gigafinId) =>
			c.Opponent.SetasideZone.OfType<Minion>().Where(m => m[DevouredBy] == gigafinId).ToList();

		private static ISimpleTask Enchanted(string enchantment) =>
			new CustomTask((g, c, s, t, st) => Generic.AddEnchantmentBlock(g, Cards.FromId(enchantment), (IPlayable)s, s));

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [CATA_139] Wickerfang - Colossal +4. After one of Wickerfang's Legs gains stats, this gains them too.
			cards["CATA_139"] = new CardDef();
			cards["CATA_139e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true } });
			// [CATA_139t..t4] Wickerfang's Leg - At the end of your turn, gain +1/+1.
			foreach (string leg in Limbs["CATA_139"])
				cards[leg] = new CardDef(new Power
				{
					Trigger = new Trigger(TriggerType.TURN_END)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						SingleTask = Enchanted("CATA_139te")
					}
				});
			cards["CATA_139te"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1)) });

			// [JAIL_330] Dalaran Champion - Divine Shield, Taunt. After this gains stats, gain an extra +1/+1 (wherever this is).
			cards["JAIL_330"] = new CardDef();
			cards["JAIL_330e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true } });

			// [CATA_150] Ragnaros, the Great Fire - Colossal +2. At the end of your turn, trigger your minions' Deathrattles.
			cards["CATA_150"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new ActivateDeathrattleTask(EntityType.MINIONS)
				}
			});
			// [CATA_150t/t1] Hand of Ragnaros - Deathrattle: Deal N damage to a random enemy.
			foreach (string hand in Limbs["CATA_150"])
				cards[hand] = new CardDef(new Power
				{
					DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					{
						List<ICharacter> enemies = M85.Enemies(c);
						if (enemies.Count == 0)
							return;
						g.OnRandomHappened(enemies.Count > 1);
						M85.Hit(s, enemies[g.Random.Next(enemies.Count)], ((IPlayable)s)[GameTag.TAG_SCRIPT_DATA_NUM_1], false);
					})
				});

			// [CATA_726] Cho'gall, Mastermind - Colossal +2. Your Arms and Soldiers destroy minions in the enemy's deck instead.
			cards["CATA_726"] = new CardDef();
			// [CATA_726t/t1] Cho's Arm / Gall's Arm - At the end of your turn, destroy the minion to the right to gain +N/+N.
			// [CATA_725t] Soldier of Cho'gall - the same, now aware of Cho'gall.
			foreach (string arm in Limbs["CATA_726"].Append("CATA_725t"))
				cards[arm] = new CardDef(new Power
				{
					Trigger = new Trigger(TriggerType.TURN_END)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						SingleTask = new CustomTask((g, c, s, t, st) => ArmDestroy(g, c, (Minion)s))
					}
				});

			// [CATA_154] Sinestra - Colossal +2. Your spells from other classes cast twice (CastSpell, SinestraDoubles).
			cards["CATA_154"] = new CardDef();
			// [CATA_154t/t1] Sinestra's Wing - When summoned, get a random spell from another class. It costs (N) less.
			foreach (string wing in Limbs["CATA_154"])
				cards[wing] = new CardDef();

			// [CATA_155] Arisen Onyxia - Colossal +2. When your hero would lose Health on your turn, gain that much max Health instead.
			cards["CATA_155"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.PREDAMAGE)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) => OnyxiaGuard(g, c, s))
				}
			});
			cards["CATA_155e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(0)) { UseScriptTag = true } });
			// [CATA_155t/t1] Onyxia's Wing - When summoned, get a random N-Cost minion. It costs Health this turn.
			foreach (string wing in Limbs["CATA_155"])
				cards[wing] = new CardDef();

			// [TSC_219] Xhilag of the Abyss - Colossal +4. At the start of your turn, increase the damage of Xhilag's Stalks by 1.
			cards["TSC_219"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						foreach (Minion stalk in M74.Row(c).Where(m => m.Card.Id.StartsWith("TSC_219t")))
							stalk[GameTag.TAG_SCRIPT_DATA_NUM_1]++;
					})
				}
			});
			// [TSC_219t..t4] Xhilag's Stalk - At the end of your turn, deal 2 damage to a random enemy.
			foreach (string stalk in Limbs["TSC_219"])
				cards[stalk] = new CardDef(new Power
				{
					Trigger = new Trigger(TriggerType.TURN_END)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							List<ICharacter> enemies = M85.Enemies(c);
							if (enemies.Count == 0)
								return;
							g.OnRandomHappened(enemies.Count > 1);
							int n = Math.Max(2, ((IPlayable)s)[GameTag.TAG_SCRIPT_DATA_NUM_1]);
							M85.Hit(s, enemies[g.Random.Next(enemies.Count)], n, false);
						})
					}
				});

			// [TSC_660] Nellie, the Great Thresher - Colossal +1. Battlecry: Discover 3 Pirates to crew Nellie's Ship!
			cards["TSC_660"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion ship = M74.Row(c).LastOrDefault(m => m.Card.Id == "TSC_660t");
					if (ship == null)
						return;
					for (int i = 0; i < 3; i++)
					{
						Card[] choices = M64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.IsRace(Race.PIRATE));
						if (choices.Length == 0)
							return;
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK, choices,
							new CustomTask((g2, c2, src, picked, st2) =>
							{
								Generic.RemoveFromZone(c2, picked);
								picked[CrewOf] = ship.Id;
								c2.SetasideZone.Add(picked);
							}));
					}
				})
			});
			// [TSC_660t] Nellie's Pirate Ship - Taunt. Deathrattle: Add Nellie's Pirate crew to your hand. They cost (1).
			cards["TSC_660t"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable pirate in c.SetasideZone.Where(p => p[CrewOf] == s.Id).ToList())
					{
						if (c.HandZone.IsFull)
							return;
						c.SetasideZone.Remove(pirate);
						pirate[CrewOf] = 0;
						Generic.AddHandPhase.Invoke(c, pirate);
						if (pirate.Zone == c.HandZone)
							Generic.AddEnchantmentBlock(g, Cards.FromId("TSC_660e"), (IPlayable)s, pirate);
					}
				})
			});
			cards["TSC_660e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) });

			// [TSC_962] Gigafin - Colossal +1. Battlecry: Devour all enemy minions. Deathrattle: Spit them back out.
			cards["TSC_962"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => EatAll(g, c, (Minion)s)),
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion victim in Inside(c, s.Id))
					{
						c.Opponent.SetasideZone.Remove(victim);
						victim[DevouredBy] = 0;
						if (c.Opponent.BoardZone.IsFull)
							continue;
						Generic.SummonBlock.Invoke(g, victim, -1, s);
					}
				})
			});
			// [TSC_962t] Gigafin's Maw - Taunt. Deathrattle: Permanently destroy all minions inside Gigafin.
			cards["TSC_962t"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					int gigafin = ((IPlayable)s)[GameTag.DISPLAYED_CREATOR];
					foreach (Minion victim in Inside(c, gigafin))
					{
						c.Opponent.SetasideZone.Remove(victim);
						victim[DevouredBy] = 0;
						c.Opponent.GraveyardZone.Add(victim);
					}
				})
			});

			// [CATA_EVENT_000] Primordial Lord - Battlecry: Get a random Colossal minion from the past. It costs (0)
			// (CATA_EVENT_000e). "From the past" = the Wild-only pool of LocationAndEnchantFixture (DarkGiftCardsGen.PastPool).
			cards["CATA_EVENT_000"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] pool = DarkGiftCardsGen.PastPool().Where(p => Cards.CanGenerate(p) && p.Type == CardType.MINION && p[GameTag.COLOSSAL] == 1).ToArray();
					if (pool.Length == 0)
						return;
					g.OnRandomHappened(pool.Length > 1);
					IPlayable got = AddToHand(c, s, pool[g.Random.Next(pool.Length)]);
					if (got != null)
						Generic.AddEnchantmentBlock(g, Cards.FromId("CATA_EVENT_000e"), (IPlayable)s, got);
				})
			});
			cards["CATA_EVENT_000e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) });

			// [TID_715] Clash of the Colossals - Add a random Colossal minion to both players' hands. Yours costs (2) less.
			cards["TID_715"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Func<Card, bool> colossal = p => p.Type == CardType.MINION && p[GameTag.COLOSSAL] == 1;
					IPlayable mine = AddToHand(c, s, M63.RandomCard(g, colossal));
					AddToHand(c.Opponent, s, M63.RandomCard(g, colossal));
					if (mine != null)
						Generic.AddEnchantmentBlock(g, Cards.FromId("TID_715e"), (IPlayable)s, mine);
				})
			});
			cards["TID_715e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(2)) });
		}
	}
}
