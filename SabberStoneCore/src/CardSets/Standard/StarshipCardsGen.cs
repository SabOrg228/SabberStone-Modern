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
using M = SabberStoneCore.CardSets.Standard.BonusMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// the Starship cards (SC_405, GDB_845, SC_401, SC_403 with its five pieces, SC_409, SC_411).
	/// A piece's "when launched" effect is the PowerTask of its enchantment; <see cref="StarshipMechanics.Launch"/> runs
	/// the PowerTasks of the ship's enchantments (replays: the launch effect is a TRIGGER block of the ship).
	/// </summary>
	internal static class StarshipCardsGen
	{
		private static readonly string[] StarportPieces = { "SC_403a", "SC_403b", "SC_403c", "SC_403d", "SC_403f" };

		private static ISimpleTask LaunchDiscount2 =>
			new CustomTask((g, c, s, t, st) => StarshipMechanics.AddLaunchDiscount(c, 2));

		/// <summary>+1/+1 for each other friendly minion (SC_405 battlecry and launch effect).</summary>
		private static ISimpleTask PlusOnePerOtherMinion => new CustomTask((g, c, s, t, st) =>
		{
			int others = c.BoardZone.GetAll().Count(m => m != s);
			for (int i = 0; i < others; i++)
				Generic.AddEnchantmentBlock(g, Cards.FromId("SC_405e"), (IPlayable)s, (Minion)s);
		});

		private static ISimpleTask OneDamageToEnemies => new DamageTask(1, EntityType.ENEMIES);

		/// <summary>Laser Barrage: 3 damage to a minion; while the player builds a Starship also to the target's neighbors.</summary>
		private static ISimpleTask LaserBarrage => new CustomTask((g, c, s, t, st) =>
		{
			var targets = new List<Minion> { (Minion)t };
			if (StarshipMechanics.Construction(c) != null)
			{
				var target = (Minion)t;
				if (target.Zone is BoardZone zone)
					foreach (int pos in new[] { target.ZonePosition - 1, target.ZonePosition + 1 })
						if (pos >= 0 && pos < zone.Count && !zone[pos].Untouchable)
							targets.Add(zone[pos]);
			}
			foreach (Minion m in targets)
				Generic.DamageCharFunc((IPlayable)s, m, 3, true);
		});

		private static readonly Dictionary<PlayReq, int> AnyMinion = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> AnyCharacter = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static CardDef OnLaunch(ISimpleTask task) => new CardDef(new Power { PowerTask = task });

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [SC_401] SCV - Battlecry: Your next Starship launch costs (2) less.
			cards["SC_401"] = new CardDef(new Power { PowerTask = LaunchDiscount2 });

			// [SC_411] Concussive Shells - Deal $2 damage and gain 2 Armor. Your next Starship launch costs (2) less.
			// Targets any character (assumption: the replays show only minion targets; the text has no "to a minion").
			cards["SC_411"] = new CardDef(AnyCharacter, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(2, EntityType.TARGET, true), new ArmorTask(2), LaunchDiscount2)
			});

			// [SC_405] Ultra-Capacitor - Starship Piece. Battlecry: Gain +1/+1 for each other friendly minion.
			// Also triggers on launch (SC_405te on the ship).
			cards["SC_405"] = new CardDef(new Power { PowerTask = PlusOnePerOtherMinion });
			cards["SC_405e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });
			cards["SC_405te"] = OnLaunch(PlusOnePerOtherMinion);

			// [SC_409] Missile Pod - Starship Piece. Battlecry: Deal 1 damage to all enemies. Also triggers on launch.
			cards["SC_409"] = new CardDef(new Power { PowerTask = OneDamageToEnemies });
			cards["SC_409e"] = OnLaunch(OneDamageToEnemies);

			// [GDB_845] Laser Barrage - Deal $3 damage to a minion. If you're building a Starship, also damage its neighbors.
			// "Its" is read as the target's neighbors (no replay shows the building case).
			cards["GDB_845"] = new CardDef(AnyMinion, new Power { PowerTask = LaserBarrage });

			// [SC_403] Starport - (Location, 2 charges) Summon a 2/1 Starship Piece with an effect when launched.
			// One of the five pieces at random (assumption: both activations in the replays gave the Banshee).
			// Activated without a target.
			EmeraldDreamMechanics.UntargetedLocations.Add("SC_403");
			cards["SC_403"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.BoardZone.IsFull)
						return;
					g.OnRandomHappened(true);
					var piece = (Minion)Entity.FromCard(c, Cards.FromId(StarportPieces[g.Random.Next(StarportPieces.Length)]));
					Generic.SummonBlock(g, piece, -1, s);
				})
			});
			foreach (string id in StarportPieces)
				cards[id] = new CardDef();

			// [SC_403a] Viking - When this is launched, gain 5 Armor.
			cards["SC_403ae"] = OnLaunch(new ArmorTask(5));
			// [SC_403b] Liberator - When this is launched, deal 2 damage to all enemy minions.
			cards["SC_403be"] = OnLaunch(new DamageTask(2, EntityType.OP_MINIONS));
			// [SC_403c] Raven - When this is launched, gain 2 random Bonus Effects.
			cards["SC_403ce"] = OnLaunch(new CustomTask((g, c, s, t, st) => M.GiveRandom(g, s, 2)));
			// [SC_403d] Banshee - When this is launched, deal 3 damage to a random enemy.
			cards["SC_403de"] = OnLaunch(ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 3));
			// [SC_403f] Medivac - Taunt. When this is launched, summon two 2/2 Marines with Taunt.
			cards["SC_403fe"] = OnLaunch(new SummonTask("SC_403t", 2));
			cards["SC_403t"] = new CardDef();
		}
	}
}
