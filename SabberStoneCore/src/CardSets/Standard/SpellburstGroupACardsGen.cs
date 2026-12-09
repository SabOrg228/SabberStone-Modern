// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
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
    public static class SpellburstGroupACardsGen
    {
        private static Trigger Spellburst(ISimpleTask effect)
        {
            return new Trigger(TriggerType.AFTER_CAST)
            {
                TriggerSource = TriggerSource.FRIENDLY,
                RemoveAfterTriggered = true,
                SingleTask = ComplexTask.Create(
                    effect,
                    new SetGameTagTask(GameTag.SPELLBURST, 0, EntityType.SOURCE))
            };
        }

        private static IPlayable DrawMatching(Game g, Controller c, Func<IPlayable, bool> predicate)
        {
            var eligible = c.DeckZone.Where(predicate).ToList();
            if (eligible.Count == 0)
                return null;
            var chosen = eligible[g.Random.Next(eligible.Count)];
            g.OnRandomHappened(eligible.Count > 1);
            return Generic.Draw(c, chosen);
        }

        public static Card[] GetMetadata() => SpellburstMetadata.GetCards();

        public static void AddAll(IDictionary<string, CardDef> cards)
        {
            // 1. GDB_454: Overzealous Healer (Priest, 1 mana, 3/3 minion)
            // Deathrattle: Restore 6 Health to enemy hero.
            // Spellburst: Silence this minion.
            cards.Add("GDB_454", new CardDef(new Power
            {
                DeathrattleTask = new HealTask(6, EntityType.OP_HERO),
                Trigger = Spellburst(new CustomTask((g, c, s, t, stack) => ((Minion)s).Silence()))
            }));

            // 2. YOP_020: Glacier Racer (Mage, 1 mana, 1/3 minion)
            // Spellburst: Deal 3 damage to all Frozen enemies.
            cards.Add("YOP_020", new CardDef(new Power
            {
                Trigger = Spellburst(new CustomTask((g, c, s, t, stack) =>
                {
                    var frozen = c.Opponent.BoardZone.GetAll().Where(m => m.IsFrozen).Cast<ICharacter>().ToList();
                    if (c.Opponent.Hero.IsFrozen)
                        frozen.Add(c.Opponent.Hero);
                    foreach (var target in frozen)
                        new DamageTask(3, EntityType.TARGET).Process(g, c, s, (IPlayable)target, stack);
                }))
            }));

            // 3. GDB_870: Eredar Skulker (Rogue, 2 mana, 1/3 minion)
            // Combo and Spellburst: Gain +2 Attack and Stealth.
            cards.Add("GDB_870", new CardDef(new Power
            {
                ComboTask = new CustomTask((g, c, s, t, stack) =>
                {
                    var m = (Minion)s;
                    m.AttackDamage += 2;
                    m.HasStealth = true;
                }),
                Trigger = Spellburst(new CustomTask((g, c, s, t, stack) =>
                {
                    var m = (Minion)s;
                    m.AttackDamage += 2;
                    m.HasStealth = true;
                }))
            }));

            // 4. SCH_182: Speaker Gidra (Neutral, 3 mana, 1/4 minion, Rush, Windfury)
            // Spellburst: Gain Attack and Health equal to the spell's Cost.
            cards.Add("SCH_182", new CardDef(new Power
            {
                Trigger = Spellburst(new CustomTask((g, c, s, t, stack) =>
                {
                    int cost = t is IPlayable p ? p.Cost : (g.CurrentEventData?.EventSource is IPlayable es ? es.Cost : 0);
                    var m = (Minion)s;
                    m.AttackDamage += cost;
                    m.BaseHealth += cost;
                }))
            }));

            // 5. GDB_310: Ethereal Oracle (Neutral, 3 mana, 2/3 minion, Spell Damage +1)
            // Spellburst: Draw 2 spells.
            cards.Add("GDB_310", new CardDef(new Power
            {
                Trigger = Spellburst(new CustomTask((g, c, s, t, stack) =>
                {
                    for (int i = 0; i < 2; i++)
                        DrawMatching(g, c, card => card.Card.Type == CardType.SPELL || card is Spell);
                }))
            }));

            // 6. GDB_330: Ur'zul Rager (Neutral, 3 mana, 5/1 minion, Lifesteal)
            // Spellburst: Attack a random enemy minion.
            cards.Add("GDB_330", new CardDef(new Power
            {
                Trigger = Spellburst(new CustomTask((g, c, s, t, stack) =>
                {
                    var targets = c.Opponent.BoardZone.GetAll().Where(m => !m.Card.Untouchable).ToList();
                    if (targets.Count > 0 && s.Zone == c.BoardZone && !((Minion)s).ToBeDestroyed)
                    {
                        var target = targets[g.Random.Next(targets.Count)];
                        g.OnRandomHappened(targets.Count > 1);
                        Generic.AttackBlock.Invoke(c, (Minion)s, target, true, false);
                    }
                }))
            }));
        }
    }
}
