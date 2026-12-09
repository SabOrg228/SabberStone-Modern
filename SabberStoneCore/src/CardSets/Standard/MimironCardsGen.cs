// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class MimironCardsGen
    {
        internal static readonly string[] Pool = ("EX1_544 NEW1_017 DRG_401 EX1_066 FP1_017 LOOT_111 SCH_713 TRL_514 UNG_807 " +
            "AV_126 AV_138 CS2_203 DED_523 DRG_068 DRG_071 EX1_590 LOOT_132 REV_023 REV_378 " +
            "TSC_926 AV_135 EX1_002 EX1_005 OG_254 BOT_540 BT_729 CFM_652 DRG_069 EX1_085 " +
            "GIL_623 REV_946 GIL_124 ICC_701 GVG_121").Split(' ');

        // The effect selector uses only observable game state.
        internal sealed class Position
        {
            public int EnemyCount, LowAttack, OneAttack, HighAttack, Taunts, Shields, Legendaries;
            public int Murlocs, Pirates, Beasts, Dragons, Mechs, Typed, EnemyArmor, EnemySecrets, EnemyLocations, EnemyHand;
            public bool EnemyWeapon, FriendlyFrozen;
        }

        internal static Position ReadPosition(Controller c)
        {
            Minion[] enemies = c.Opponent.BoardZone.GetAll().Where(m => m.Card.Type == CardType.MINION).ToArray();
            return new Position
            {
                EnemyCount = enemies.Length,
                LowAttack = enemies.Count(m => m.AttackDamage <= 2),
                OneAttack = enemies.Count(m => m.AttackDamage <= 1),
                HighAttack = enemies.Count(m => m.AttackDamage >= 7),
                Taunts = enemies.Count(m => m.HasTaunt),
                Shields = enemies.Concat(c.BoardZone.GetAll()).Count(m => m.HasDivineShield),
                Legendaries = enemies.Count(m => m.Card.Rarity == Rarity.LEGENDARY),
                Murlocs = enemies.Count(m => m.IsRace(Race.MURLOC)),
                Pirates = enemies.Count(m => m.IsRace(Race.PIRATE)),
                Beasts = enemies.Count(m => m.IsRace(Race.BEAST)),
                Dragons = enemies.Count(m => m.IsRace(Race.DRAGON)),
                Mechs = enemies.Count(m => m.IsRace(Race.MECHANICAL)),
                Typed = enemies.Count(m => m.Card.GetRawRace() != Race.INVALID || m.Card.HasMultipleRaces),
                EnemyArmor = c.Opponent.Hero.Armor,
                EnemySecrets = c.Opponent.SecretZone.Count(p => p.IsSecret),
                EnemyLocations = c.Opponent.BoardZone.OfType<Location>().Count(),
                EnemyHand = c.Opponent.HandZone.Count,
                EnemyWeapon = c.Opponent.Hero.Weapon != null,
                FriendlyFrozen = c.BoardZone.GetAll().Any(m => m.IsFrozen)
            };
        }

        // Approximation: useful tech receives more weight; a small floor keeps every fixed-pool
        // card possible. These weights are hypotheses, not reconstructed server probabilities.
        internal static Dictionary<string, double> Weights(Position p)
        {
            var w = Pool.ToDictionary(id => id, _ => 0.15);
            w["FP1_017"] = 4;
            w["SCH_713"] = 3;
            w["REV_378"] = 3;
            w["REV_946"] = 3;
            w["ICC_701"] = 2;
            w["DRG_401"] = 2;
            w["DRG_071"] = 1;
            w["CS2_203"] = 1 + Math.Min(3, p.EnemyCount);
            w["TSC_926"] = 1 + Math.Min(5, p.EnemyCount);
            w["REV_023"] = 1 + 12 * p.EnemyLocations;
            w["AV_135"] = 1;
            if (p.EnemyWeapon) w["EX1_066"] += 30;
            if (p.EnemyCount >= 4) w["EX1_085"] += 40;
            if (p.EnemyCount >= 3) w["CFM_652"] += 5;
            if (p.EnemyCount >= 2)
            {
                w["AV_126"] += 4 + p.EnemyCount;
                w["TRL_514"] += 3;
            }
            if (p.EnemyCount > 0) w["GIL_623"] += Math.Max(1, 6 - p.EnemyHand);
            if (p.EnemyHand >= 6) w["GVG_121"] += p.EnemyHand - 4;
            if (p.EnemyArmor > 0) w["DRG_069"] += 12 + Math.Min(8, p.EnemyArmor);
            if (p.EnemySecrets > 0) { w["EX1_544"] += 4; w["OG_254"] += 4; }
            w["LOOT_111"] += 4 * p.OneAttack;
            w["GIL_124"] += 5 * p.LowAttack;
            w["EX1_005"] += 5 * p.HighAttack;
            w["EX1_002"] += 8 * p.Taunts;
            w["EX1_590"] += 8 * p.Shields;
            w["AV_138"] += 4 * p.Legendaries;
            w["NEW1_017"] += 4 * p.Murlocs;
            w["UNG_807"] += 4 * p.Pirates;
            w["DED_523"] += 4 * p.Beasts;
            w["LOOT_132"] += 4 * p.Dragons;
            w["BOT_540"] += 4 * p.Mechs;
            if (p.Typed >= 2) w["BT_729"] += 5;
            if (p.FriendlyFrozen) w["DRG_068"] += 10;
            return w;
        }

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            cards["BE_588"] = new CardDef(new SabberStoneCore.Enchants.Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!c.BoardZone.GetAll().Any(m => m.Card.Type == CardType.MINION && m.IsRace(Race.MECHANICAL))) return;
                    Dictionary<string, double> weights = Weights(ReadPosition(c));
                    var offers = new List<Card>(3);
                    for (int i = 0; i < 3; i++)
                    {
                        double roll = g.Random.NextDouble() * weights.Values.Sum();
                        string chosen = weights.Keys.Last();
                        foreach (var pair in weights)
                        {
                            roll -= pair.Value;
                            if (roll < 0) { chosen = pair.Key; break; }
                        }
                        offers.Add(Cards.FromId(chosen));
                        weights.Remove(chosen);
                    }
                    g.OnRandomHappened(true);
                    Generic.CreateChoiceCards(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers.ToArray(), null);
                })
            });
        }
    }
}
