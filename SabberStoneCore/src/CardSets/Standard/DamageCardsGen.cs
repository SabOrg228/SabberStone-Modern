// SPDX-License-Identifier: AGPL-3.0-or-later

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
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class DamageCardsGen
	{
		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> AnyTargetIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }
		};

		private static readonly Dictionary<PlayReq, int> MinionTargetIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static bool Alive(ICharacter ch) => ch != null && !ch.ToBeDestroyed && ch.Health > 0;

		private static int Hit(IEntity source, ICharacter target, int amount, bool spellDamage = true) =>
			Generic.DamageCharFunc.Invoke((IPlayable)source, target, amount, spellDamage);

		/// <summary>Living, touchable minions of <paramref name="c"/> (in board order).</summary>
		private static List<Minion> Minions(Controller c) =>
			M74.Row(c).Where(m => !m.Untouchable && Alive(m)).ToList();

		private static List<Minion> AllMinions(Controller c) =>
			Minions(c).Concat(Minions(c.Opponent)).ToList();

		/// <summary>Enemy hero and living enemy minions.</summary>
		private static List<ICharacter> Enemies(Controller c) =>
			Minions(c.Opponent).Cast<ICharacter>().Append(c.Opponent.Hero).Where(Alive).ToList();

		/// <summary>
		/// <paramref name="amount"/> single points of damage, each at a random character of <paramref name="pool"/>
		/// (re-read for every point, so the dead are skipped). Spell Damage is not applied.
		/// </summary>
		private static void RandomSplit(Game g, IEntity source, int amount, System.Func<List<ICharacter>> pool)
		{
			for (int i = 0; i < amount; i++)
			{
				ICharacter victim = M74.RandomOf(g, pool());
				if (victim == null)
					break;
				Hit(source, victim, 1, false);
			}
		}

		/// <summary>Deals <paramref name="amount"/> to each of <paramref name="targets"/>.</summary>
		private static void HitAll(IEntity source, IEnumerable<ICharacter> targets, int amount, bool spellDamage = true)
		{
			foreach (ICharacter ch in targets.ToList())
				Hit(source, ch, amount, spellDamage);
		}

		private static CustomTask SplitEnemies(int amount) =>
			new CustomTask((g, c, s, t, st) => RandomSplit(g, s, amount, () => Enemies(c)));

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [BE_071] Shadow Dance - Deal 1 damage to all undamaged enemies.
			cards["BE_071"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					HitAll(s, Enemies(c).Where(e => e.Damage == 0).ToList(), 1))
			});

			// [BE_284] The Cold Dark Void - Deal 4 damage to a minion and 2 damage to its neighbors.
			cards["BE_284"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target) || !(target.Zone is BoardZone))
						return;
					Minion[] neighbors = target.GetAdjacentMinions();
					Hit(s, target, 4);
					foreach (Minion n in neighbors)
						Hit(s, n, 2);
				})
			});

			// [BE_EVENT_102] Dark Terraforming - Deal 5 damage to a minion. This continues to the left and right with 1 less damage.
			// Spell Damage does not change it.
			cards["BE_EVENT_102"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion[] row = M74.Row(t.Controller);
					int pos = System.Array.IndexOf(row, (Minion)t);
					if (pos < 0)
						return;
					for (int d = 0; d <= 4; d++)
					{
						int damage = 5 - d;
						if (pos - d >= 0)
							Hit(s, row[pos - d], damage, false);
						if (d > 0 && pos + d < row.Length)
							Hit(s, row[pos + d], damage, false);
					}
				})
			});

			// [BT_732] Scavenging Shivarra - Battlecry: Deal 6 damage randomly split among all other minions.
			cards["BT_732"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					RandomSplit(g, s, 6, () => AllMinions(c).Where(m => m != s).Cast<ICharacter>().ToList()))
			});

			// [BT_717] Burrowing Scorpid - Battlecry: Deal 2 damage. If that kills the target, gain Stealth.
			cards["BT_717"] = new CardDef(AnyTargetIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var target = t as ICharacter;
					if (target == null)
						return;
					Hit(s, target, 2, false);
					if (!Alive(target))
						((Minion)s).HasStealth = true;
				})
			});

			// [DEEP_011] Burning Heart - Deal 2 damage to a minion. If it survives, give your hero +3 Attack this turn.
			cards["DEEP_011"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var target = (Minion)t;
					Hit(s, target, 2);
					if (Alive(target))
						M74.Enchant(g, s, c.Hero, "DEEP_011e");
				})
			});
			cards["DEEP_011e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3)) { IsOneTurnEffect = true } });

			// [DMF_522] Minefield - Deal 5 damage randomly split among all minions. Spell Damage does not change it.
			cards["DMF_522"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					RandomSplit(g, s, 5, () => AllMinions(c).Cast<ICharacter>().ToList()))
			});

			// [CATA_491] Eldritch Tentacles - Deal 3 damage to all minions. Repeat this with 1 less damage.
			cards["CATA_491"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int damage = 3; damage >= 1; damage--)
						HitAll(s, AllMinions(c), damage, false);
				})
			});

			// [CATA_581] Decimation - Deal 1 damage to all minions. (Improved for each minion on the battlefield.)
			cards["CATA_581"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Minion> all = AllMinions(c);
					HitAll(s, all, 1 + all.Count);
				})
			});

			// [CATA_978] Sindragosa's Triumph - Deal 8 damage to a minion. Reduce the Cost of a random card in your hand by the excess damage.
			cards["CATA_978"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var target = (Minion)t;
					int excess = 8 - target.Health;
					Hit(s, target, 8, false);
					if (excess <= 0)
						return;
					IPlayable card = M74.RandomOf(g, c.HandZone.ToList());
					if (card != null)
						M74.Enchant(g, s, card, "CATA_978e", excess);
				})
			});
			cards["CATA_978e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(0)) { UseScriptTag = true } });

			// [EDR_468] Eggbasher - Battlecry: Deal 1 damage to a minion and give it +4 Attack.
			cards["EDR_468"] = new CardDef(MinionTargetIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var target = t as Minion;
					if (target == null)
						return;
					Hit(s, target, 1, false);
					if (Alive(target))
						M74.Enchant(g, s, target, "EDR_468e1");
				})
			});
			cards["EDR_468e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(4)) });

			// [GDB_460] Divine Star - Deal 3 damage to a minion. Give a random minion in your hand +3 Health.
			cards["GDB_460"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Hit(s, (Minion)t, 3);
					IPlayable minion = M74.RandomOf(g, c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList());
					if (minion != null)
						M74.Enchant(g, s, minion, "GDB_460e2");
				})
			});
			cards["GDB_460e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(3)) });

			// [JAIL_225] Nab - Deal 3 damage to a minion. If it dies, shuffle a copy of it into your deck that costs (2).
			cards["JAIL_225"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var target = (Minion)t;
					Hit(s, target, 3);
					if (Alive(target))
						return;
					IPlayable copy = Entity.FromCard(c, target.Card);
					if (Generic.ShuffleIntoDeck.Invoke(c, s, copy))
						M74.Enchant(g, s, copy, "GBL_006e");
				})
			});
			// Cost = 2 (the enchantment exists in the client data, the engine has no definition for it)
			cards["GBL_006e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(2)) });

			// [TOY_370] Triplewick Trickster - Battlecry: Deal 2 damage to a random enemy, three times.
			cards["TOY_370"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 3; i++)
					{
						ICharacter victim = M74.RandomOf(g, Enemies(c));
						if (victim == null)
							break;
						Hit(s, victim, 2, false);
					}
				})
			});

			// [TOY_508] Pop-Up Book - Deal 2 damage. Summon two 0/1 Frogs with Taunt.
			cards["TOY_508"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.TARGET, true),
					new SummonTask("hexfrog", 2))
			});

			// [TLC_221] Sizzling Swarm - Deal 3 damage. Summon that many 2/1 Sizzling Cinders.
			cards["TLC_221"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int dealt = Hit(s, (ICharacter)t, 3);
					if (dealt > 0)
						new SummonTask("TLC_249", dealt).Process(g, c, s, t, st);
				})
			});
			// [TLC_249] Sizzling Cinder - Deathrattle: Deal 2 damage randomly split among all enemies.
			cards["TLC_249"] = new CardDef(new Power { DeathrattleTask = SplitEnemies(2) });

			// [SCH_253] Cycle of Hatred - Deal 3 damage to all minions. Summon a 3/3 Spirit for every minion killed.
			cards["SCH_253"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Minion> all = AllMinions(c);
					HitAll(s, all, 3);
					int killed = all.Count(m => !Alive(m));
					if (killed > 0)
						new SummonTask("SCH_253t", killed).Process(g, c, s, t, st);
				})
			});
			cards["SCH_253t"] = new CardDef();

			// [SW_046] City Tax - Tradeable, Lifesteal. Deal 1 damage to all enemy minions.
			cards["SW_046"] = new CardDef(new Power
			{
				PowerTask = new DamageTask(1, EntityType.OP_MINIONS, true)
			});

			// [ETC_072] Beatboxer - Combo: Deal 4 damage randomly split among all enemies.
			cards["ETC_072"] = new CardDef(new Power { ComboTask = SplitEnemies(4) });

			// [VAC_460] Oh, Manager! - Deal 2 damage. Combo: Get a Coin.
			cards["VAC_460"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = new DamageTask(2, EntityType.TARGET, true),
				ComboTask = ComplexTask.Create(
					new DamageTask(2, EntityType.TARGET, true),
					new AddCardTo("GAME_005", EntityType.HAND))
			});

			// [SCH_509] Brain Freeze - Freeze a minion. Combo: Also deal 3 damage to it.
			cards["SCH_509"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new SetGameTagTask(GameTag.FROZEN, 1, EntityType.TARGET),
				ComboTask = ComplexTask.Create(
					new SetGameTagTask(GameTag.FROZEN, 1, EntityType.TARGET),
					new DamageTask(3, EntityType.TARGET, true))
			});

			// [AV_325] Undying Disciple - Taunt. Deathrattle: Deal damage equal to this minion's Attack to all enemy minions.
			cards["AV_325"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					HitAll(s, Minions(c.Opponent), ((Minion)s).AttackDamage, false))
			});

			// [CORE_BT_201] Augmented Porcupine - same as BT_201 (PrimeCardsGen, registered earlier).
			cards["CORE_BT_201"] = cards["BT_201"];
		}
	}
}
