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
using SabberStoneCore.Tasks.SimpleTasks;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class CataclysmSpecialCardsGen
    {
        private const GameTag MagmawInitialized = (GameTag)90870;
        internal const GameTag MagmawFilling = (GameTag)90871;
        internal static readonly string[] MagmawBodies =
            { "CATA_550t", "CATA_550t2", "CATA_550t3", "CATA_550t4", "CATA_550t5", "CATA_550t6" };

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["EDR_489"] = new CardDef(new Power
            { PowerTask = new AddEnchantmentTask("EDR_489e1", EntityType.CONTROLLER) });
            cards["EDR_489e1"] = new CardDef(new Power());
            cards["EDR_489e2"] = new CardDef(new Power());
            cards["FIR_951"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    Card[] offers = new[] { "FIR_951t2", "FIR_951t3", "FIR_951t4" }.Select(Cards.FromId).ToArray();
                    Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers,
                        new CustomTask((g2, c2, s2, t2, st2) =>
                        {
                            int amount = t2.Card.Id == "FIR_951t2" ? 10 : t2.Card.Id == "FIR_951t3" ? 20 : 30;
                            if (c2.TrySpendCorpses(amount)) M74.Enchant(g2, s2, s2, "FIR_951e", amount);
                        }));
                })
            });
            cards["FIR_951e"] = new CardDef(new Power
            { Enchant = new Enchant(Effects.AttackHealth_N(0)) { UseScriptTag = true } });
            foreach (string id in new[] { "FIR_951t2", "FIR_951t3", "FIR_951t4" })
                cards[id] = new CardDef(new Power
                {
                    PowerTask = new CustomTask((g, c, s, t, st) =>
                    {
                        int amount = s.Card.Id == "FIR_951t2" ? 10 : s.Card.Id == "FIR_951t3" ? 20 : 30;
                        if (t is Minion && c.TrySpendCorpses(amount)) M74.Enchant(g, s, t, "FIR_951e", amount);
                    })
                });
            cards["CATA_550"] = new CardDef(new Power
            { PowerTask = new CustomTask((g, c, s, t, st) => SpawnMagmaw((Minion)s)) });
            cards["CATA_550e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) });
            foreach (string id in MagmawBodies)
                cards[id] = new CardDef(new Power
                {
                    DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        Minion target = M74.RandomOf(g, M74.Row(c).Where(m => m != s && !m.ToBeDestroyed).ToList());
                        if (target != null) M74.Enchant(g, s, target, "CATA_550e1");
                    })
                });
        }

        internal static bool CostsOpponentHealth(IPlayable p) => !(p is HeroPower) &&
            p.Controller.AppliedEnchantments?.Any(e => e.Card.Id == "EDR_489e1") == true;

        internal static bool PayOpponentHealth(IPlayable p)
        {
            Controller c = p.Controller;
            int amount = Math.Min(10, Math.Max(0, p.Cost));
            if (c.Opponent.Hero.Health < amount) return false;
            Enchantment marker = c.AppliedEnchantments.First(e => e.Card.Id == "EDR_489e1");
            marker.Remove();
            if (p is Playable played) played.PlayedManaCost = 0;
            p[GameTag.TAG_LAST_KNOWN_COST_IN_HAND] = p.Cost;
            c.Opponent.Hero.Damage += amount;
            CardEventCounters.OnHeroHealthChanged(c.Opponent.Hero);
            return true;
        }

        internal static void ResetMagmawInHand(IPlayable card)
        {
            if (card.Card.Id != "CATA_550") return;
            card.NativeTags.Remove(MagmawInitialized);
            card.NativeTags.Remove(MagmawFilling);
        }

        internal static void SpawnMagmaw(Minion source)
        {
            if (source == null || source.Card.Id != "CATA_550" || source.IsSilenced || source.ToBeDestroyed ||
                source.Health <= 0 || source.Zone != source.Controller.BoardZone || source[MagmawFilling] > 0) return;
            if (source[MagmawInitialized] == 0)
            {
                source[MagmawInitialized] = 1;
                source[GameTag.TAG_SCRIPT_DATA_NUM_1] = 99;
            }
            source[MagmawFilling] = 1;
            try
            {
                Controller c = source.Controller;
                while (!c.BoardZone.IsFull && source[GameTag.TAG_SCRIPT_DATA_NUM_1] > 0 &&
                    source.Zone == c.BoardZone && !source.ToBeDestroyed && !source.IsSilenced)
                {
                    int slot = Array.FindIndex(MagmawBodies, id => !c.BoardZone.Any(m => m.Card.Id == id &&
                        m[GameTag.DISPLAYED_CREATOR] == source.Id));
                    if (slot < 0) break;
                    var body = (Minion)Entity.FromCard(c, Cards.FromId(MagmawBodies[slot]),
                        new EntityData { { GameTag.DISPLAYED_CREATOR, source.Id } });
                    source[GameTag.TAG_SCRIPT_DATA_NUM_1]--;
                    Generic.SummonBlock.Invoke(source.Game, body, Math.Min(c.BoardZone.Count, source.ZonePosition + slot + 1), source);
                }
            }
            finally { source[MagmawFilling] = 0; }
        }

        internal static void RefillMagmaws(Game game)
        {
            foreach (Minion minion in game.Player1.BoardZone.GetAll().Concat(game.Player2.BoardZone.GetAll())
                .Where(m => m.Card.Id == "CATA_550").OrderBy(m => m.OrderOfPlay).ToArray())
                SpawnMagmaw(minion);
        }
    }
}
