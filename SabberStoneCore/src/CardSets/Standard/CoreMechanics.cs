// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class CoreMechanics
    {
        internal const GameTag AlibiUntil = (GameTag)90150, EdgesUntil = (GameTag)90151,
            CoinMode = (GameTag)90152, Kidnapped = (GameTag)90153, Soul = (GameTag)90154,
            NorgannonTaxUntil = (GameTag)90155, NorgannonTax = (GameTag)90156;

        internal static int Cost(IPlayable p, int cost)
        {
            if (p is HeroPower) return cost;
            if (p[CoilfangConstrictorCardsGen.InfiniteCost] > 0) return CoilfangConstrictorCardsGen.Infinity; // END_018
            Controller c = p.Controller;
            if (p.Zone?.Type == Zone.HAND && c[NorgannonTaxUntil] > 0)
                cost += c[NorgannonTax];
            cost = DeathwardenCardsGen.Cost(p, cost);
            if (c.BoardZone.Concat(c.Opponent.BoardZone).Any(m => m.Card.Id == "TTN_924" &&
                !m.IsSilenced && !m.IsDead && !m.Untouchable))
                cost = Math.Max(2, cost);
            return cost;
        }

        internal static bool CanPlay(IPlayable p) => p.Zone != p.Controller.HandZone ||
            p.Controller[EdgesUntil] == 0 ||
            p.ZonePosition == 0 || p.ZonePosition == p.Controller.HandZone.Count - 1;

        // These replacements act on the whole hit, before armor is spent. Positive fatigue is also damage.
        internal static bool ReplaceDamage(Hero hero, IPlayable source, int damage)
        {
            if (damage <= 0 || hero.IsImmune) return false;
            // JAIL_443 The Living Plague: attacks on heroes shuffle that many Blights instead of dealing damage.
            if (source is Minion plague && plague.Card.Id == "JAIL_443" && !plague.IsSilenced)
            {
                for (int i = 0; i < damage; i++)
                    Generic.ShuffleIntoDeck.Invoke(hero.Controller, plague,
                        Entity.FromCard(hero.Controller, Cards.FromId("JAIL_443t")));
                return true;
            }
            Weapon w = hero.Weapon;
            if (w == null || w.ToBeDestroyed) return false;
            if (w.Card.Id == "CORE_BT_781" || w.Card.Id == "BT_781")
            {
                w.Damage++;
                return true;
            }
            if (w.Card.Id == "ETC_084" && hero.Game.CurrentPlayer == hero.Controller)
            {
                hero.TakeHeal(w, 2);
                w.Damage++;
                return true;
            }
            return false;
        }

        internal static int LimitDamage(Hero hero, int damage) =>
            hero[AlibiUntil] > 0 ? Math.Min(1, damage) : damage;

        internal static void OnTurnStart(Controller c) => c.Hero[AlibiUntil] = 0;
        internal static void OnTurnEnd(Controller c)
        {
            c[EdgesUntil] = 0;
            c[NorgannonTaxUntil] = 0;
            c[NorgannonTax] = 0;
        }

        internal static Minion Summon(Controller c, string id, IEntity source, int pos = -1)
        {
            if (c.BoardZone.IsFull) return null;
            var m = (Minion)Entity.FromCard(c, Cards.FromId(id));
            Generic.SummonBlock(c.Game, m, pos, source);
            return m;
        }

        internal static IPlayable Add(Controller c, string id, IEntity source, int pos = -1)
        {
            if (c.HandZone.IsFull) return null;
            IPlayable p = Entity.FromCard(c, Cards.FromId(id));
            p[GameTag.CREATOR] = source.Id;
            c.HandZone.Add(p, pos);
            return p;
        }

        internal static void ChooseEntities(Controller c, IEntity source, IEnumerable<IPlayable> candidates, ISimpleTask after)
        {
            int[] ids = candidates.Select(p => p.Id).ToArray();
            if (ids.Length == 0) return;
            var choice = new Choice(c) { ChoiceType = ChoiceType.GENERAL, ChoiceAction = ChoiceAction.STACK,
                SourceId = source.Id, Choices = ids.ToList(), AfterChooseTask = after };
            if (c.Choice == null) c.Choice = choice;
            else { Choice last = c.Choice; while (last.NextChoice != null) last = last.NextChoice; last.NextChoice = choice; }
        }

        internal static void OnEnterHand(IPlayable p)
        {
            if ((p.Card.Id == "GAME_005" || p.Card.Id == "JAIL_504t" || p.Card.Id == "JAIL_504t2" || p.Card.Id == "JAIL_504t3") &&
                p.Controller[CoinMode] > 0 && p.Card.Id != CoinId(p.Controller[CoinMode]))
                Generic.ChangeEntityBlock(p.Controller, p, Cards.FromId(CoinId(p.Controller[CoinMode])), false);
        }

        internal static string CoinId(int mode) => mode == 1 ? "JAIL_504t" : mode == 2 ? "JAIL_504t2" : "JAIL_504t3";

        // Called after an entire hand mutation. Both stars leave before damage triggers can mutate the hand again.
        internal static void Stars(Controller c)
        {
            if (c[(GameTag)90157] != 0) return;
            c[(GameTag)90157] = 1;
            try
            {
            for (int i = 0; i + 1 < c.HandZone.Count; i++)
            {
                IPlayable a = c.HandZone[i], b = c.HandZone[i + 1];
                if (!(a.Card.Id == "GDB_118t" && b.Card.Id == "GDB_118t2" ||
                      a.Card.Id == "GDB_118t2" && b.Card.Id == "GDB_118t")) continue;
                c.GraveyardZone.Add(c.HandZone.Remove(b));
                c.GraveyardZone.Add(c.HandZone.Remove(a));
                foreach (ICharacter enemy in c.Opponent.BoardZone.GetAll().Where(m => !m.Untouchable)
                    .Cast<ICharacter>().Concat(new[] { c.Opponent.Hero }).ToArray())
                    Generic.DamageCharFunc(a, enemy, 5, true);
                i = -1;
            }
            }
            finally { c[(GameTag)90157] = 0; }
        }

        internal static void SecretRevealed(IPlayable secret)
        {
            int soul = secret[Soul];
            if (soul == 0) return;
            secret[Soul] = 0;
            for(int i=0;i<soul;i++) Summon(secret.Controller, "REV_829", secret);
        }
    }
}
