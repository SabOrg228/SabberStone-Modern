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

namespace SabberStoneCore.CardSets.Standard
{
    internal static class AssembleCardsGen
    {
        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            foreach (string id in new[] { "BE_044", "BE_045", "BE_087", "BE_114", "BE_229", "BE_257",
                "BE_262", "BE_553", "BE_571", "BE_740", "BE_851" })
            {
                string root = id;
                cards[id] = new CardDef(new Power { PowerTask = Assemble(root) });
            }
            cards["BE_702"] = new CardDef(new Power { ComboTask = Assemble("BE_702") });
            cards["BE_087t"] = new CardDef();
            // Donors that are absent from the engine as printed cards: their enchantments live here.
            // [BT_416e] Raging Felscreamer - the next Demon you play costs (2) less.
            cards["BT_416e"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
                {
                    Condition = SelfCondition.IsRace(Race.DEMON),
                    RemoveTrigger = (TriggerType.PLAY_MINION, SelfCondition.IsRace(Race.DEMON))
                }
            });
            // [TLC_257e1] Loh, the Living Legend - your minions cost (5) this game.
            cards["TLC_257e1"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.SetCost(5)) { Condition = SelfCondition.IsMinion }
            });
            cards["BE_740e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3)) });
            cards["BE_257e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });
            cards["BE_257e"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    EitherTurn = true,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (s is Enchantment enchant && enchant.Target is IPlayable target &&
                            target.Zone == target.Controller.HandZone && target.Controller == g.CurrentPlayer)
                            Generic.AddEnchantmentBlock(g, Cards.FromId("BE_257e2"), enchant.Creator, target);
                    })
                }
            });
        }

        private static ISimpleTask Assemble(string root) => new CustomTask((g, c, s, t, st) =>
        {
            if (root == "BE_087")
                for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
                    Generic.SummonBlock.Invoke(g, (Minion)Entity.FromCard(c, Cards.FromId("BE_087t")), -1, s);
            AssembleMechanics.Begin(g, c, (IPlayable)s, root, new CustomTask((g2, c2, s2, selected, st2) =>
            {
                if (selected is Minion minion && minion.Zone == c2.HandZone)
                {
                    if (root == "BE_114") Effects.ReduceCost(2).ApplyTo(minion);
                    if (root == "BE_740") Generic.AddEnchantmentBlock(g2, Cards.FromId("BE_740e"), (IPlayable)s2, minion);
                    if (root == "BE_257") Generic.AddEnchantmentBlock(g2, Cards.FromId("BE_257e"), (IPlayable)s2, minion);
                }
                if (root == "BE_571")
                    foreach (Minion held in c2.HandZone.OfType<Minion>().ToArray())
                    {
                        Effects.Attack_N(2).ApplyTo(held);
                        Effects.Health_N(2).ApplyTo(held);
                    }
                if (root == "BE_553") Generic.AddHandPhase.Invoke(c2, Entity.FromCard(c2, Cards.FromId("BE_553t")));
            }));
        });
    }
}
