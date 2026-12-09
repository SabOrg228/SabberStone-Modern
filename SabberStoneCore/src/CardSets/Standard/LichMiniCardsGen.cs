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
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using CardEffects = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class LichMiniCardsGen
	{
		private static readonly Race[] MinionTypes =
		{
			Race.DRAENEI, Race.UNDEAD, Race.MURLOC, Race.DEMON, Race.MECHANICAL, Race.ELEMENTAL,
			Race.BEAST, Race.TOTEM, Race.PIRATE, Race.DRAGON, Race.NAGA, Race.QUILBOAR
		};

		private static bool AssignType(IPlayable minion, Dictionary<Race, int> assigned, HashSet<Race> visited, Game game)
		{
			foreach (Race race in MinionTypes)
			{
				if (!minion.Card.IsRace(race) || !visited.Add(race))
					continue;
				if (assigned.TryGetValue(race, out int otherId) && !AssignType(game.IdEntityDic[otherId], assigned, visited, game))
					continue;
				assigned[race] = minion.Id;
				return true;
			}
			return false;
		}

		private static void DrawMinionTypes(Game game, Controller controller)
		{
			if (controller.DeckZone.Any(card => card.Card.Class == CardClass.NEUTRAL))
				return;
			IPlayable[] candidates = controller.DeckZone.Where(card => card.Card.Type == CardType.MINION).ToArray();
			game.OnRandomHappened(candidates.Length > 1);
			candidates.Shuffle(game.Random);

			// One card represents one type. Move an already assigned dual-type card when another type can use it.
			var assigned = new Dictionary<Race, int>();
			foreach (IPlayable card in candidates)
				AssignType(card, assigned, new HashSet<Race>(), game);
			foreach (Race race in MinionTypes)
				if (assigned.TryGetValue(race, out int id) && game.IdEntityDic[id].Zone == controller.DeckZone)
					Generic.Draw(controller, game.IdEntityDic[id]);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			var discoverElemental = Pools.Discover(card => card.Type == CardType.MINION && card.IsRace(Race.ELEMENTAL));
			cards["NX2_003"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.SpellCastPreviousOwnTurn)
						discoverElemental.Process(g, c, s, t, st);
				})
			});

			var summonMurlocs = new SummonTask("NX2_007t", 3);
			cards["NX2_007"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.NumElementalsPlayedLastTurn > 0)
						summonMurlocs.Process(g, c, s, t, st);
				})
			});
			cards["NX2_007t"] = new CardDef();

			cards["NX2_016"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion minion in CardEffects.Row(c).Where(m => m.Card.IsRace(Race.DEMON) || m.Card.IsRace(Race.MURLOC)))
						CardEffects.Enchant(g, s, minion, "NX2_016e");
				})
			});
			cards["NX2_016e"] = new CardDef(new Power { DeathrattleTask = new SummonTask("NX2_016t") });
			cards["NX2_016t"] = new CardDef();

			cards["NX2_023"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => DrawMinionTypes(g, c))
			});
		}
	}
}
