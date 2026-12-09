// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class UnderbrushTrackerCardsGen
    {
        internal const GameTag ShuffleActions = (GameTag)90933;
        internal const GameTag ResolvedSpells = (GameTag)90934;

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["TLC_520"] = new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => p.Controller[ShuffleActions])
            });
            cards["REV_316"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.SELF,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (!(s is Minion blade) || blade.Zone != c.BoardZone || blade.ToBeDestroyed || blade.Health <= 0) return;
                        var weapon = (Weapon)CreateForm(c, blade, "REV_316t");
                        c.Hero.AddWeapon(weapon);
                        weapon.Power?.Trigger?.Activate(weapon);
                        if (weapon.AppliedEnchantments != null)
                            foreach (Enchantment enchantment in weapon.AppliedEnchantments)
                                enchantment.Power?.Trigger?.Activate(enchantment);
                        blade.ActivatedTrigger?.Remove();
                        c.SetasideZone.Add(c.BoardZone.Remove(blade));
                    })
                }
            });
            cards["REV_316t"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (!(s is Weapon weapon) || c.Hero.Weapon != weapon || weapon.ToBeDestroyed || weapon.Durability <= 0) return;
                        var blade = (Minion)CreateForm(c, weapon, "REV_316");
                        c.Hero.ClearWeapon();
                        c.SetasideZone.Add(weapon);
                        Generic.SummonBlock.Invoke(g, blade, -1, weapon);
                    })
                }
            });
        }

        // Power.log creates a new entity and carries enchantments, base health and damage
        // between forms. Attack counters and board auras belong to the old entity.
        private static IPlayable CreateForm(Controller c, IPlayable source, string id)
        {
            var tags = new EntityData((EntityData)source.NativeTags);
            foreach (GameTag tag in new[] { GameTag.ENTITY_ID, GameTag.CONTROLLER, GameTag.ZONE,
                GameTag.ZONE_POSITION, GameTag.CARDTYPE, GameTag.EXHAUSTED, GameTag.NUM_ATTACKS_THIS_TURN,
                GameTag.JUST_PLAYED, GameTag.ATTACKING, GameTag.DEFENDING, GameTag.SUMMONED,
                GameTag.HEALTH, GameTag.DURABILITY })
                tags.Remove(tag);
            tags[GameTag.DISPLAYED_CREATOR] = source.Id;
            tags[GameTag.DAMAGE] = source[GameTag.DAMAGE];
            tags[GameTag.ATK] = source is Minion minion ? minion.AttackDamage - (minion.AuraEffects?.ATK ?? 0) : ((Weapon)source).AttackDamage;
            tags[source is Minion ? GameTag.DURABILITY : GameTag.HEALTH] = source is Minion m
                ? m.BaseHealth - (m.AuraEffects?.Health ?? 0) : source[GameTag.DURABILITY];
            IPlayable result = Entity.FromCard(c, Cards.FromId(id), tags);
            if (result is Minion restored)
            {
                restored.AttackDamage = tags[GameTag.ATK];
                restored.BaseHealth = tags[GameTag.HEALTH];
                restored.Damage = source[GameTag.DAMAGE];
            }
            // Temporary enchantments expire on the current form, even if it changes twice.
            for (int i = 0; i < c.Game.OneTurnEffects.Count; i++)
            {
                var entry = c.Game.OneTurnEffects[i];
                if (entry.entityId != source.Id) continue;
                GameTag mapped = entry.effect.Tag;
                if (source is Minion && mapped == GameTag.HEALTH) mapped = GameTag.DURABILITY;
                else if (source is Weapon && mapped == GameTag.DURABILITY) mapped = GameTag.HEALTH;
                bool stat = mapped == GameTag.ATK || mapped == GameTag.HEALTH || mapped == GameTag.DURABILITY;
                c.Game.OneTurnEffects[i] = (result.Id, stat ?
                    new Effect(mapped, entry.effect.Operator, entry.effect.Value) : entry.effect);
            }
            foreach (Enchantment old in source.AppliedEnchantments?.ToArray() ?? new Enchantment[0])
            {
                Enchantment copy = Enchantment.GetInstance(c, old.Creator, result, old.Card);
                foreach (var tag in old.NativeTags)
                    if (tag.Key != GameTag.ENTITY_ID && tag.Key != GameTag.ATTACHED &&
                        tag.Key != GameTag.CONTROLLER && tag.Key != GameTag.ZONE && tag.Key != GameTag.CREATOR)
                        copy[tag.Key] = tag.Value;
                copy.CapturedCard = old.CapturedCard;
                copy.CapturedDeathrattleCard = old.CapturedDeathrattleCard;
                old.OngoingEffect?.Clone(copy);
                old.Remove();
            }
            return result;
        }
    }
}
