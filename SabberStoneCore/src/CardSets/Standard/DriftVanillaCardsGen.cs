// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Supports 44 collectible Vanilla printings and five
    /// four exact reprints the build-251952 snapshot carries but the card table did not, plus Kabal Lackey's
    /// enchantment (group A). Metadata: <see cref="DriftVanillaMetadata"/>.
    ///
    /// A Vanilla card whose text matches its 251952 prototype shares the prototype CardDef. A Vanilla card
    /// whose text predates a rebalance gets its own Power with the old numbers or targets; the prototype
    /// keeps the 251952 behavior. Core and Wonders Choose One reprints name the options of their source
    /// card: the snapshot has no CORE_/WON_ option entities, and the default is the card id + "a"/"b".
    /// BAR_313 (Priest of An'she) stays out: it is the quarantine (generated card helper/34ScopeTest).
    /// </summary>
    internal static class DriftVanillaCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Aliases(cards);
            OldVanilla(cards);
            TokensAndEnchantments(cards);
        }

        private static void Aliases(IDictionary<string, CardDef> cards)
        {
            foreach (string id in new[]
            {
                "CS2_038", "CS2_088", "CS2_221", "EX1_002", "EX1_005", "EX1_009", "EX1_045",
                "EX1_170", "EX1_522", "EX1_258", "EX1_277", "EX1_289", "EX1_323", "EX1_365", "EX1_384",
                "EX1_390", "EX1_393", "EX1_412", "EX1_414", "EX1_572", "EX1_613", "EX1_614", "EX1_620", "EX1_625"
            })
            {
                CardDef src = cards[id];
                cards["VAN_" + id] = new CardDef(src.Entourage, src.PlayReqs, src.Power);
            }

            cards["VAN_NEW1_003"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_TARGET_WITH_RACE, 15 }
            }, cards["NEW1_003"].Power);
            cards["VAN_EX1_312"] = new CardDef(new Power { PowerTask = new DestroyTask(EntityType.ALLMINIONS) });

            foreach ((string alias, string source, string[] options) in new[]
            {
                ("CORE_AT_037", "AT_037", new[] { "AT_037a", "AT_037b" }),
                ("CORE_OG_047", "OG_047", new[] { "OG_047a", "OG_047b" }),
                ("Core_LOE_115", "LOE_115", new[] { "LOE_115a", "LOE_115b" }),
                ("WON_302", "OG_202", new[] { "OG_202a", "OG_202b" })
            })
            {
                CardDef src = cards[source];
                cards[alias] = new CardDef(options, src.PlayReqs, src.Power);
            }
        }

        private static void OldVanilla(IDictionary<string, CardDef> cards)
        {
            // Classic Mind Control Tech takes a random enemy minion.
            cards["VAN_EX1_085"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.OP_MINIONS),
                    new FuncPlayablesTask(minions => minions.Count >= 4 ? minions : new List<SabberStoneCore.Model.Entities.IPlayable>()),
                    new RandomTask(1, EntityType.STACK),
                    new ControlTask(EntityType.STACK))
            });

            // [VAN_CS2_009] Mark of the Wild - Give a minion Taunt and +2/+2.
            cards["VAN_CS2_009"] = new CardDef(cards["CS2_009"].PlayReqs, new Power
            {
                PowerTask = new AddEnchantmentTask("VAN_CS2_009e", EntityType.TARGET)
            });

            // [VAN_CS2_042] Fire Elemental - Battlecry: Deal 3 damage. UnregisteredCardsGen shared CS2_042, now 4.
            cards["VAN_CS2_042"] = new CardDef(cards["CS2_042"].PlayReqs, new Power
            {
                PowerTask = new DamageTask(3, EntityType.TARGET)
            });

            // [VAN_CS2_097] Truesilver Champion - Whenever your hero attacks, restore 2 Health to it.
            cards["VAN_CS2_097"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.ATTACK)
                {
                    TriggerSource = TriggerSource.HERO,
                    SingleTask = new HealTask(2, EntityType.HERO)
                }
            });

            // [VAN_CS2_233] Blade Flurry - Destroy your weapon and deal its damage to all enemies.
            cards["VAN_CS2_233"] = new CardDef(cards["CS2_233"].PlayReqs, new Power
            {
                PowerTask = ComplexTask.Create(
                    new GetGameTagTask(GameTag.ATK, EntityType.WEAPON),
                    new DamageNumberTask(EntityType.ENEMIES, true),
                    new DestroyTask(EntityType.WEAPON))
            });

            // [VAN_EX1_103] Coldlight Seer - Battlecry: Give ALL other Murlocs +2 Health.
            cards["VAN_EX1_103"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.ALLMINIONS_NOSOURCE),
                    new FilterStackTask(SelfCondition.IsRace(Race.MURLOC)),
                    new AddEnchantmentTask("EX1_103e", EntityType.STACK))
            });

            // [VAN_EX1_134] SI:7 Agent - Combo: Deal 2 damage.
            cards["VAN_EX1_134"] = new CardDef(cards["EX1_134"].PlayReqs, new Power
            {
                ComboTask = new DamageTask(2, EntityType.TARGET)
            });

            // [VAN_EX1_145] Preparation - The next spell you cast this turn costs (3) less.
            cards["VAN_EX1_145"] = new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("VAN_EX1_145o", EntityType.CONTROLLER)
            });

            // [VAN_EX1_165] Druid of the Claw - Choose One: Charge; or +2 Health and Taunt.
            // Vanilla has no Choose Both form: with Fandral both options run (VAN_EX1_165a/b default ids).
            cards["VAN_EX1_165"] = new CardDef(new Power());

            // Lord Jaraxxus keeps his original minion battlecry in the Vanilla printing.
            cards["VAN_EX1_323"] = new CardDef(new Power
            {
                PowerTask = new ReplaceHeroTask("EX1_323h", "EX1_323w", "EX1_tk33")
            });

            // [VAN_EX1_169] Innervate - Gain 2 Mana Crystals this turn only.
            cards["VAN_EX1_169"] = new CardDef(new Power
            {
                PowerTask = new TempManaTask(2)
            });

            // [VAN_EX1_294] Mirror Entity - When your opponent plays a minion, summon a copy of it.
            // "When": the copy is made on play, before the Battlecry (251952 EX1_294 is "After").
            cards["VAN_EX1_294"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.PLAY_MINION)
                {
                    SingleTask = ComplexTask.Create(
                        new ConditionTask(EntityType.EVENT_SOURCE, SelfCondition.IsNotDead, SelfCondition.IsNotUntouchable),
                        new FlagTask(true, ComplexTask.Secret(
                            new SummonCopyTask(EntityType.EVENT_SOURCE))))
                }
            });

            // [VAN_EX1_509] Murloc Tidecaller - Whenever a Murloc is summoned, gain +1 Attack (either side).
            cards["VAN_EX1_509"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.SUMMON)
                {
                    Condition = SelfCondition.IsRace(Race.MURLOC),
                    SingleTask = new AddEnchantmentTask("EX1_509e", EntityType.SOURCE)
                }
            });

            // [VAN_EX1_536] Eaglehorn Bow - Whenever a Secret is revealed, gain +1 Durability (either side).
            cards["VAN_EX1_536"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.SECRET_REVEALED)
                {
                    SingleTask = new AddEnchantmentTask("EX1_536e", EntityType.WEAPON)
                }
            });

            // [VAN_EX1_549] Bestial Wrath - Give a Beast +2 Attack and Immune this turn (any side).
            cards["VAN_EX1_549"] = new CardDef(new Dictionary<PlayReq, int>
                { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_TARGET_WITH_RACE, (int)Race.BEAST } }, new Power
            {
                PowerTask = new AddEnchantmentTask("EX1_549o", EntityType.TARGET)
            });

            // [VAN_EX1_571] Force of Nature - Summon three 2/2 Treants with Charge that die at the end of the turn.
            cards["VAN_EX1_571"] = new CardDef(cards["EX1_571"].PlayReqs, new Power
            {
                PowerTask = new SummonTask("VAN_EX1_tk9b", 3)
            });

            // [VAN_EX1_609] Snipe - Secret: When your opponent plays a minion, deal 4 damage to it.
            cards["VAN_EX1_609"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
                {
                    SingleTask = ComplexTask.Create(
                        new ConditionTask(EntityType.EVENT_SOURCE, SelfCondition.IsNotDead, SelfCondition.IsNotUntouchable),
                        new FlagTask(true, ComplexTask.Secret(
                            new DamageTask(4, EntityType.TARGET, true))))
                }
            });

            // [VAN_NEW1_008] Ancient of Lore - Choose One: Draw 2 cards; or Restore 5 Health.
            cards["VAN_NEW1_008"] = new CardDef(cards["NEW1_008"].PlayReqs, new Power());

            // [VAN_NEW1_014] Master of Disguise - Battlecry: Give a friendly minion Stealth (permanent).
            cards["VAN_NEW1_014"] = new CardDef(cards["NEW1_014"].PlayReqs, new Power
            {
                PowerTask = new SetGameTagTask(GameTag.STEALTH, 1, EntityType.TARGET)
            });
        }

        private static void TokensAndEnchantments(IDictionary<string, CardDef> cards)
        {
            // [VAN_CS2_009e] Mark of the Wild - +2/+2 and Taunt.
            cards["VAN_CS2_009e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2), Effects.TauntEff)
            });

            // [VAN_EX1_145o] Preparation - The next spell you cast this turn costs (3) less.
            cards["VAN_EX1_145o"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(3))
                {
                    Condition = SelfCondition.IsSpell,
                    RemoveTrigger = (TriggerType.CAST_SPELL, null)
                }
            });

            cards["VAN_EX1_165a"] = new CardDef(new Power
            {
                PowerTask = new TransformTask("VAN_EX1_165t1", EntityType.SOURCE)
            });
            cards["VAN_EX1_165b"] = new CardDef(new Power
            {
                PowerTask = new TransformTask("VAN_EX1_165t2", EntityType.SOURCE)
            });
            cards["VAN_EX1_165t1"] = new CardDef();
            cards["VAN_EX1_165t2"] = new CardDef();

            cards["VAN_NEW1_008a"] = new CardDef(new Power
            {
                PowerTask = new DrawTask(2)
            });
            cards["VAN_NEW1_008b"] = new CardDef(cards["NEW1_008b"].PlayReqs, new Power
            {
                PowerTask = new HealTask(5, EntityType.TARGET)
            });

            // [VAN_EX1_tk9b] Treant - Charge. At the end of the turn, destroy this minion.
            cards["VAN_EX1_tk9b"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    EitherTurn = true,
                    SingleTask = new DestroyTask(EntityType.SOURCE)
                }
            });

            // [CFM_066e] Kabal Lackey - Your next Secret this turn costs (1). Card set-local entity, see metadata.
            cards["CFM_066e"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.SetCost(1))
                {
                    Condition = SelfCondition.IsSecret,
                    RemoveTrigger = (TriggerType.CAST_SPELL, SelfCondition.IsSecret)
                }
            });
        }
    }
}
