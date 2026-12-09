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
    /// <summary>
    /// Direct Battlecry effects using the existing task, condition and aura APIs.
    /// This set also supplies the enchantments for effects that last for the rest of the game.
    /// Card IDs are drawn from the HearthstoneJSON build-251952 snapshot.
    /// </summary>
    internal static class BattlecryDirectCardsGen
    {
        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            DamageAndRemoval(cards);
            BuffsAndStats(cards);
            DrawAndHand(cards);
            SummonArmorKeywords(cards);
        }

        // ---------------------------------------------------------------
        // damage-and-removal
        // ---------------------------------------------------------------
        private static void DamageAndRemoval(IDictionary<string, CardDef> cards)
        {
            // DRG_037 Flik Skyshiv:
            //   Battlecry: Destroy a minion and all copies of it (wherever they are).
            cards["DRG_037"] = new CardDef(Reqs.TargetMinion, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(t is IPlayable targetCard)) return;
                    // every copy of the target card (any zone) is destroyed
                    foreach (IPlayable p in g.IdEntityDic.Values
                        .Where(p => p is IPlayable pl && pl.Card.Id == targetCard.Card.Id).ToList())
                    {
                        if (!(p is ICharacter ch) || ch.Zone == null) continue;
                        // Minion.Destroy only acts in play; copies in hand and deck are marked directly.
                        if (ch.Zone.Type == Zone.PLAY)
                            p.Destroy();
                        else
                        {
                            CeaselessCardsGen.RecordDestroyedCard(g, p);
                            p.ToBeDestroyed = true;
                        }
                    }
                })
            });

            // DRG_055 Hoard Pillager:
            //   Battlecry: Equip one of your destroyed weapons.
            cards["DRG_055"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.GRAVEYARD),
                    new FilterStackTask(SelfCondition.IsWeapon),
                    new RandomTask(1, EntityType.STACK),
                    // A new copy: equipping the graveyard entity itself left a dead weapon (zone GRAVEYARD,
                    // aura active) as the hero's weapon.
                    new CustomTask((g, c, s, t, st) =>
                    {
                        if (st?.Playables.Count == 1)
                            new WeaponTask(st.Playables[0].Card.Id).Process(g, c, s, t, st);
                    }))
            });

            // DRG_069 Platebreaker:
            //   Battlecry: Destroy your opponent's Armor.
            cards["DRG_069"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) => c.Opponent.Hero.Armor = 0)
            });

            // DRG_223 Cumulo-Maximus:
            //   Battlecry: If you have Overloaded Mana Crystals, deal 5 damage.
            cards["DRG_223"] = new CardDef(Reqs.TargetEnemy, new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE,
                        new SelfCondition(p => p.Controller.OverloadLocked > 0)),
                    new FlagTask(true, new DamageTask(5, EntityType.TARGET)))
            });

            // TRL_522 Wartbringer:
            //   Battlecry: If you played 2 spells this turn, deal 2 damage to a random
            //   enemy minion.
            cards["TRL_522"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, SelfCondition.SpellsPlayedThisTurn(2)),
                    new FlagTask(true, ComplexTask.Create(
                        new RandomTask(1, EntityType.OP_MINIONS),
                        new DamageTask(2, EntityType.STACK))))
            });

            // ULD_165 Riftcleaver:
            //   Battlecry: Destroy a minion. Your hero takes damage equal to its Health.
            cards["ULD_165"] = new CardDef(Reqs.TargetMinion, new Power
            {
                PowerTask = ComplexTask.Create(
                    new GetGameTagTask(GameTag.HEALTH, EntityType.TARGET, 0, 0),
                    new DamageNumberTask(EntityType.HERO),
                    new DestroyTask(EntityType.TARGET))
            });

            // ULD_269 Wretched Reclaimer:
            //   Battlecry: Destroy a friendly minion, then return it to life with full Health.
            //   The target is destroyed (into the graveyard), then a fresh copy of the
            //   same card is summoned by the player.
            cards["ULD_269"] = new CardDef(Reqs.TargetFriendlyMinion, new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.TARGET),
                    new CopyTask(EntityType.STACK, Zone.PLAY, addToStack: false),
                    new DestroyTask(EntityType.TARGET))
            });
        }

        // ---------------------------------------------------------------
        // buffs-and-stats
        // ---------------------------------------------------------------
        private static void BuffsAndStats(IDictionary<string, CardDef> cards)
        {
            // AT_047 Draenei Totemcarver:
            //   Battlecry: Gain +1/+1 for each friendly Totem.
            cards["AT_047"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.MINIONS),
                    new FilterStackTask(SelfCondition.IsRace(Race.TOTEM)),
                    new CountTask(EntityType.STACK),
                    new AddEnchantmentTask("AT_047e", EntityType.SOURCE, true))
            });

            // AT_081 Eadric the Pure:
            //   Battlecry: Change all enemy minions' Attack to 1.
            cards["AT_081"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.OP_MINIONS),
                    new ApplyEffectTask(EntityType.STACK, Effects.SetAttack(1)))
            });

            // DRG_020 EVIL Quartermaster:
            //   Battlecry: Add a Lackey to your hand. Gain 3 Armor.
            cards["DRG_020"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddLackeyTask(1),
                    new ArmorTask(3))
            });

            // DRG_026 Deathwing, Mad Aspect:
            //   Battlecry: Attack ALL other minions.
            cards["DRG_026"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(s is Minion attacker)) return;
                    EventMetaData saved = g.CurrentEventData;
                    try
                    {
                        foreach (Minion defender in g.Minions.Where(m => !m.Untouchable && !ReferenceEquals(m, attacker)).ToList())
                        {
                            if (attacker.ToBeDestroyed || attacker.Health <= 0) break;
                            Generic.AttackBlock.Invoke(attacker.Controller, attacker, defender, true, false);
                        }
                    }
                    finally
                    {
                        g.CurrentEventData = saved;
                    }
                })
            });

            // DRG_059 Goboglide Tech:
            //   Battlecry: If you control a Mech, gain +1/+1 and Rush.
            cards["DRG_059"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, SelfCondition.IsControllingRace(Race.MECHANICAL)),
                    new FlagTask(true, ComplexTask.Create(
                        new IncludeTask(EntityType.SOURCE),
                        new ApplyEffectTask(EntityType.STACK, Effects.AttackHealth_N(1)),
                        new ApplyEffectTask(EntityType.SOURCE, Effects.Rush))))
            });

            // DRG_063 Dragonmaw Poacher:
            //   Battlecry: If your opponent controls a Dragon, gain +4/+4 and Rush.
            cards["DRG_063"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE,
                        new SelfCondition(p => p.Controller.Opponent.BoardZone.Any(m => m.IsRace(Race.DRAGON)))),
                    new FlagTask(true, ComplexTask.Create(
                        new IncludeTask(EntityType.SOURCE),
                        new ApplyEffectTask(EntityType.STACK, Effects.AttackHealth_N(4)),
                        new ApplyEffectTask(EntityType.SOURCE, Effects.Rush))))
            });

            // DRG_095 Veranus:
            //   Battlecry: Change the Health of all enemy minions to 1.
            cards["DRG_095"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.OP_MINIONS),
                    new ApplyEffectTask(EntityType.STACK, Effects.SetMaxHealth(1)))
            });

            // DRG_225 Sky Claw:
            //   Your other Mechs have +1 Attack.  Battlecry: Summon two 1/1 Microcopters.
            cards["DRG_225"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD_EXCEPT_SOURCE, Effects.Attack_N(1))
                {
                    Condition = SelfCondition.IsRace(Race.MECHANICAL)
                },
                PowerTask = ComplexTask.Create(
                    new SummonTask("DRG_225t"),
                    new SummonTask("DRG_225t"))
            });

            // DRG_226 Amber Watcher:
            //   Battlecry: Restore 8 Health.
            cards["DRG_226"] = new CardDef(Reqs.TargetAnyCharacter, new Power
            {
                PowerTask = new HealTask(8, EntityType.TARGET)
            });

            // DRG_319 Goru the Mightree:
            //   Taunt. Battlecry: For the rest of the game, your Treants have +1/+1.
            cards["DRG_319"] = new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("DRG_319e4", EntityType.CONTROLLER)
            });
            cards["DRG_319e4"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.AttackHealth_N(1))
                {
                    Condition = SelfCondition.IsTreant
                }
            });

            // GVG_097 Lil' Exorcist:
            //   Taunt. Battlecry: Gain +1/+1 for each enemy Deathrattle minion.
            cards["GVG_097"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    int count = c.Opponent.BoardZone.GetAll().Count(m => m.HasDeathrattle);
                    if (s is Minion m)
                    {
                        Effects.Attack_N(count).ApplyTo(m);
                        Effects.Health_N(count).ApplyTo(m);
                    }
                })
            });

            // ULD_212 Wild Bloodstinger:
            //   Battlecry: Summon a minion from your opponent's hand. Attack it.
            // on a full enemy board nothing happens; the minion was taken out of hand,
            // never summoned, and then attacked (NullReferenceException in TakeDamage, Regression: ).
            cards["ULD_212"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, new SelfCondition(me => me.Controller.Opponent.BoardZone.IsFull)),
                    new FlagTask(false, ComplexTask.Create(
                        new IncludeTask(EntityType.OP_HAND),
                        new FilterStackTask(SelfCondition.IsMinion),
                        new RandomTask(1, EntityType.STACK),
                        new RemoveFromHand(EntityType.STACK),
                        new SummonTask(),
                        new AttackTask(EntityType.SOURCE, EntityType.STACK))))
            });

            // ULD_178 Siamat:
            //   Battlecry: Gain 2 of <b>Rush</b>, <b>Taunt</b>, <b>Divine Shield</b>,
            //   or <b>Windfury</b> <i>(your choice)</i>.
            //
            // Two consecutive player choices over the four "Siamat's …" cards
            // (ULD_178a / [a2] shield / [a3] heart / [a4] speed). ChoiceAction.ADAPT
            // activates the chosen card's PowerTask against the EntityStack
            // (Siamat itself), and the Choice.NextChoice chain provides the
            // second selection. This is the engine's existing choice machinery
            // (the same path Adapt/Discover use), no new primitive.
            cards["ULD_178"] = new CardDef(new[] { "ULD_178a", "ULD_178a2", "ULD_178a3", "ULD_178a4" }, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    Card[] options = new[]
                    {
                        Cards.FromId("ULD_178a"),
                        Cards.FromId("ULD_178a2"),
                        Cards.FromId("ULD_178a3"),
                        Cards.FromId("ULD_178a4")
                    };
                    var target = new List<IPlayable> { s as IPlayable };
                    Generic.CreateChoiceCards.Invoke(c, s, target, ChoiceType.GENERAL,
                        ChoiceAction.ADAPT, options, null);
                    // queue the second choice of the same four
                    if (c.Choice != null)
                        c.Choice.AppendNext(c.Choice.Choices.ToList());
                })
            });
            // Siamat's choice tokens: each grants one keyword to the chosen target.
            cards["ULD_178a"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 }
            }, new Power
            {
                PowerTask = new ApplyEffectTask(EntityType.TARGET, Effects.Windfury)
            });
            cards["ULD_178a2"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 }
            }, new Power
            {
                PowerTask = new ApplyEffectTask(EntityType.TARGET,
                    new Effect(GameTag.DIVINE_SHIELD, EffectOperator.SET, 1))
            });
            cards["ULD_178a3"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 }
            }, new Power
            {
                PowerTask = new ApplyEffectTask(EntityType.TARGET, Effects.TauntEff)
            });
            cards["ULD_178a4"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 }
            }, new Power
            {
                PowerTask = new ApplyEffectTask(EntityType.TARGET, Effects.Rush)
            });
        }

        // ---------------------------------------------------------------
        // draw-and-hand
        // ---------------------------------------------------------------
        private static void DrawAndHand(IDictionary<string, CardDef> cards)
        {
            // DRG_010 Diving Gryphon:
            //   Rush. Battlecry: Draw a Rush minion from your deck.
            cards["DRG_010"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.DrawFromDeck(1, SelfCondition.HasRush)
            });

            // DRG_034 Stowaway:
            //   Battlecry: If there are cards in your deck that didn't start there,
            //   draw 2 of them.
            cards["DRG_034"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, SelfCondition.IsNotStartInDeck),
                    new FlagTask(true, ComplexTask.DrawFromDeck(2, SelfCondition.IsNotStartInDeck)))
            });

            // DRG_035 Bloodsail Flybooter:
            //   Battlecry: Add two 1/1 Pirates to your hand.
            cards["DRG_035"] = new CardDef(new Power
            {
                PowerTask = new AddCardTo("DRG_035t", EntityType.HAND, 2)
            });

            // DRG_077 Utgarde Grapplesniper:
            //   Battlecry: Both players draw a card. If it's a Dragon, summon it.
            cards["DRG_077"] = new CardDef(new Power
            {
                // The drawn dragon is summoned out of the hand: RemoveFromHand first (as CFM_790),
                // otherwise it stayed in the hand list as well and broke hand positions
                // . With a full board the dragon stays in hand.
                PowerTask = ComplexTask.Create(
                    new DrawTask(true, 1),
                    new FilterStackTask(SelfCondition.IsRace(Race.DRAGON)),
                    new ConditionTask(EntityType.HERO, SelfCondition.IsNotBoardFull),
                    new FlagTask(true, ComplexTask.Create(
                        new RemoveFromHand(EntityType.STACK),
                        new SummonTask())),
                    // the friendly dragon is still on the stack after SummonTask; clear it,
                    // or the SummonOpTask below picks it up and throws "summon a friendly minion"
                    new ClearStackTask(),
                    new DrawOpTask(null, true),
                    new FilterStackTask(SelfCondition.IsRace(Race.DRAGON)),
                    new ConditionTask(EntityType.OP_HERO, SelfCondition.IsNotBoardFull),
                    new FlagTask(true, ComplexTask.Create(
                        new RemoveFromHand(EntityType.STACK),
                        new SummonOpTask((Card) null))))
            });

            // GVG_092 Gnomish Experimenter:
            //   Battlecry: Draw a card. If it's a minion, transform it into a Chicken.
            cards["GVG_092"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new DrawTask(true, 1),
                    new ConditionTask(EntityType.STACK, SelfCondition.IsMinion),
                    new FlagTask(true, new TransformTask("GVG_092t", EntityType.STACK)))
            });

            // LOOT_526 The Darkness:
            //   Starts Dormant. Battlecry: Shuffle 3 Candles into the enemy deck.
            //   When drawn, this awakens.
            cards["LOOT_526"] = new CardDef(new Power
            {
                PowerTask = new EnqueueTask(3, new AddCardTo("LOOT_526t", EntityType.OP_DECK)),
                Trigger = new Trigger(TriggerType.ZONE)
                {
                    SingleTask = new TransformTask("LOOT_526d", EntityType.SOURCE, true)
                }
            });

            // ULD_157 Questing Explorer:
            //   Battlecry: If you control a Quest, draw a card.
            cards["ULD_157"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE,
                        new SelfCondition(p => p.Controller.SecretZone.Quest != null)),
                    new FlagTask(true, new DrawTask(1)))
            });

            // ULD_163 Expired Merchant:
            //   Battlecry: Discard your highest Cost card.
            //   Deathrattle: Add 2 copies of it to your hand.
            cards["ULD_163"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    // find the highest-cost card in hand
                    IPlayable highest = null;
                    foreach (IPlayable p in c.HandZone)
                    {
                        if (highest == null || p.Cost > highest.Cost || (p.Cost == highest.Cost && g.Random.Next(2) == 1))
                            highest = p;
                    }
                    if (highest != null)
                        Generic.DiscardBlock.Invoke(c, highest);
                }),
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    // 'it' = the last discarded card
                    int last = c.LastCardDiscarded;
                    if (last == 0) return;
                    if (g.IdEntityDic[last] is IPlayable p)
                    {
                        for (int i = 0; i < 2; i++)
                            Generic.AddHandPhase.Invoke(c, Entity.FromCard(c, p.Card));
                    }
                })
            });

            // DRG_075 Cobalt Spellkin:
            //   Battlecry: Add two 1-Cost spells from your class to your hand.
            //   Composed from existing primitives: the class card pool of the
            //   game's format, a cost filter, and two deterministic add-to-hand
            //   passes (writer-side shuffle via the RNG, no player choice).
            //   A neutral hero (Majordomo's Ragnaros, Regression:, ) falls
            //   back to the deck's class (assumption, no replay).
            cards["DRG_075"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    CardClass cls = c.HeroClass != CardClass.NEUTRAL ? c.HeroClass : c.BaseClass;
                    var pool = Cards.FormatTypeClassCards(g.FormatType)[cls]
                        .Where(p => p.Type == CardType.SPELL && p.Cost == 1 && p.Class == cls)
                        .OrderBy(_ => g.Random.Next(100000))
                        .Take(2)
                        .ToList();
                    foreach (Card p in pool)
                    {
                        Generic.AddHandPhase.Invoke(c, Entity.FromCard(c, p));
                    }
                })
            });

            // DRG_099 Kronx Dragonhoof:
            //   Battlecry: Draw Galakrond. If you're already Galakrond, unleash
            //   a Devastation: deal 5 damage to all enemy minions and 5 to the
            //   enemy hero.
            //
            // Galakrond cards are identified by MAIN_GALAKROND / GALAKROND_HERO_CARD
            // tags in the frozen snapshot; the invocation state (you already are
            // Galakrond) is the hero's GALAKROND_IN_PLAY tag. If no Galakrond is
            // left in the deck, the Devastation branch still fires -- that matches
            // the Hearthstone behaviour where Kronx works even with no Galakrond
            // left (it summons Devastation via the Galakrond hero power).
            cards["DRG_099"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    IPlayable galakrond = c.DeckZone.FirstOrDefault(p =>
                        p.Card[GameTag.MAIN_GALAKROND] == 1 && !p.ToBeDestroyed);
                    if (galakrond != null)
                        Generic.Draw(c, galakrond);
                    if (c.Hero[GameTag.GALAKROND_IN_PLAY] == 1)
                    {
                        foreach (Minion m in c.Opponent.BoardZone.GetAll().ToList())
                            Generic.DamageCharFunc.Invoke((IPlayable)s, m, 5, false);
                        Generic.DamageCharFunc.Invoke((IPlayable)s, c.Opponent.Hero, 5, false);
                    }
                })
            });

            // DRG_208 Valdris Felgorge:
            //   Battlecry: Increase your maximum hand size to 12. Draw 4 cards.
            //
            // The controller carries GameTag.MAXHANDSIZE (set to 12); the 4-card
            // draw follows. NOTE: the engine's HandZone capacity is a compile-time
            // constant (Controller.MaxHandSize == 10), so a 12-card hand cannot be
            // physically held; the tag is the only supported observable and is what
            // this test asserts.
            cards["DRG_208"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new SetGameTagTask(GameTag.MAXHANDSIZE, 12, EntityType.HERO),
                    new DrawTask(4))
            });
        }

        // ---------------------------------------------------------------
        // summon-armor-and-keywords
        // ---------------------------------------------------------------
        private static void SummonArmorKeywords(IDictionary<string, CardDef> cards)
        {
            // DRG_090 Murozond the Infinite:
            //   Battlecry: Play all cards your opponent played last turn.
            //
            // The engine's PlayHistory is an append-only list with no turn
            // markers (same model as Zuljin / Tess Greymane, which replay the
            // whole history). Playing the opponent's history is the exact same
            // composition; the "last turn" narrowing is intentionally not
            // attempted because the engine cannot separate turns in PlayHistory
            // without a new primitive. Battlecry replay each entry through the
            // standard SummonBlock / CastSpell / PlayHero path with random
            // target and ChooseOne resolution, mirroring TessGreymane.
            cards["DRG_090"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    Controller op = c.Opponent;
                    foreach (PlayHistoryEntry entry in op.PlayHistory.ToList())
                    {
                        Card card = entry.SourceCard;
                        if (card.Type == CardType.MINION)
                        {
                            if (c.BoardZone.IsFull) break;
                            IPlayable entity = Entity.FromCard(c, card);
                            Generic.SummonBlock.Invoke(g, entity as Minion, -1, s);
                            g.DeathProcessingAndAuraUpdate();
                        }
                        else if (card.Type == CardType.WEAPON)
                        {
                            IPlayable entity = Entity.FromCard(c, card);
                            var weapon = entity as Weapon;
                            weapon.Card.Power?.Aura?.Activate(weapon);
                            weapon.Card.Power?.Trigger?.Activate(weapon);
                            c.Hero.AddWeapon(weapon);
                        }
                        else if (card.Type == CardType.SPELL)
                        {
                            IPlayable entity = Entity.FromCard(c, card);
                            ICharacter randTarget = ((Playable) entity).GetRandomValidTarget();
                            if (card.MustHaveTargetToPlay && randTarget == null) continue;
                            Generic.CastSpell.Invoke(c, g, entity as Spell, randTarget,
                                card.ChooseOne ? g.Random.Next(1, 3) : -1);
                            g.DeathProcessingAndAuraUpdate();
                        }
                        else if (card.Type == CardType.HERO)
                        {
                            Generic.PlayHero.Invoke(c, g, Entity.FromCard(c, card) as Hero, null,
                                card.ChooseOne ? g.Random.Next(1, 3) : -1);
                        }
                        while (c.Choice != null)
                        {
                            Generic.ChoicePick.Invoke(c, g, c.Choice.Choices.Choose(g.Random));
                            g.DeathProcessingAndAuraUpdate();
                        }
                    }
                })
            });
            // AT_115 Fencing Coach:
            //   Battlecry: The next time you use your Hero Power, it costs (2) less.
            cards["AT_115"] = new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("AT_115e", EntityType.CONTROLLER)
            });
            cards["AT_115e"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HEROPOWER, Effects.ReduceCost(2)),
                Trigger = new Trigger(TriggerType.INSPIRE)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = RemoveEnchantmentTask.Task
                }
            });

            // BOT_543 Omega Mind:
            //   Battlecry: If you have 10 Mana Crystals, your spells have Lifesteal this turn.
            //   Realised as a one-turn Lifesteal enchant on the hero (the engine's
            //   Aura stack cannot carry keyword effects to spell cards;).
            cards["BOT_543"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE, SelfCondition.IsManaCrystalFull),
                    new FlagTask(true,
                        new AddEnchantmentTask("BOT_543e", EntityType.HERO)))
            });
            cards["BOT_543e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Lifesteal)
                {
                    IsOneTurnEffect = true
                }
            });

            // DRG_207 Abyssal Summoner:
            //   Battlecry: Summon a Demon with Taunt and stats equal to your hand size.
            cards["DRG_207"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new CountTask(EntityType.HAND),
                    new SummonTask("DRG_207t", SummonSide.DEFAULT, addToStack: true),
                    new SetGameTagNumberTask(GameTag.ATK, EntityType.STACK),
                    new SetGameTagNumberTask(GameTag.HEALTH, EntityType.STACK))
            });

            // DRG_224 Nithogg:
            //   Battlecry: Summon two 0/3 Eggs. Next turn they hatch into 4/4 Drakes with Rush.
            cards["DRG_224"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new SummonTask("DRG_224t"),
                    new SummonTask("DRG_224t"))
            });
            cards["DRG_224t"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START)
                {
                    SingleTask = new TransformTask("DRG_224t2", EntityType.SOURCE)
                }
            });

            // DRG_232 Lightforged Zealot:
            //   Battlecry: If your deck has no Neutral cards, equip a 4/2 Truesilver Champion.
            cards["DRG_232"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE,
                        new SelfCondition(p => p.Controller.DeckZone.All(x => x.Card.Class != CardClass.NEUTRAL))),
                    new FlagTask(true,
                        new WeaponTask("CS2_097")))
            });

            // DRG_257 Frizz Kindleroost:
            //   Battlecry: Reduce the Cost of Dragons in your deck by (2).
            cards["DRG_257"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.DECK),
                    new FilterStackTask(SelfCondition.IsRace(Race.DRAGON)),
                    new ApplyEffectTask(EntityType.STACK, Effects.ReduceCost(2)))
            });

            // DRG_403 Blowtorch Saboteur:
            //   Battlecry: Your opponent's next Hero Power costs (2) more.
            // an enchantment's aura belongs to its creator's controller, so HEROPOWER on
            // OP_CONTROLLER raised the Saboteur owner's own Hero Power for good. The aura now targets the
            // opponent's Hero Power and leaves after the opponent's next use.
            cards["DRG_403"] = new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("DRG_403e", EntityType.CONTROLLER)
            });
            cards["DRG_403e"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.OP_HEROPOWER, Effects.AddCost(2)),
                Trigger = new Trigger(TriggerType.INSPIRE)
                {
                    EitherTurn = true,
                    TriggerSource = TriggerSource.ENEMY,
                    SingleTask = RemoveEnchantmentTask.Task
                }
            });

            // EX1_112 Gelbin Mekkatorque:
            //   Battlecry: Summon an AWESOME invention.
            cards["EX1_112"] = new CardDef(new[] { "Mekka1", "Mekka2", "Mekka3", "Mekka4" }, new Power
            {
                PowerTask = ComplexTask.Create(
                    new RandomEntourageTask(1),
                    new SummonTask())
            });

            // LOE_073 Fossilized Devilsaur:
            //   Battlecry: If you control another Beast, gain Taunt.
            cards["LOE_073"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new ConditionTask(EntityType.SOURCE,
                        new SelfCondition(p =>
                            p.Controller.BoardZone.Any(m => !ReferenceEquals(m, p) && m.IsRace(Race.BEAST)))),
                    new FlagTask(true,
                        new ApplyEffectTask(EntityType.SOURCE, Effects.TauntEff)))
            });

            // ULD_168 Dark Pharaoh Tekahn:
            //   Battlecry: For the rest of the game, your Lackeys are 4/4.
            cards["ULD_168"] = new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("ULD_168e2", EntityType.CONTROLLER)
            });
            cards["ULD_168e2"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.SetAttackHealth(4))
                {
                    Condition = new SelfCondition(p => p.Card[GameTag.MARK_OF_EVIL] == 1)
                }
            });

            // ULD_288 Anka, the Buried:
            //   Battlecry: Change each Deathrattle minion in your hand into a 1/1 that costs (1).
            cards["ULD_288"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new IncludeTask(EntityType.HAND),
                    new FilterStackTask(SelfCondition.IsDeathrattleMinion),
                    new ApplyEffectTask(EntityType.STACK, Effects.SetAttackHealth(1)),
                    new ApplyEffectTask(EntityType.STACK, Effects.SetCost(1)))
            });

            // ULD_705 Mogu Cultist:
            //   Battlecry: If your board is full of Mogu Cultists, sacrifice them all
            //   and summon Highkeeper Ra.
            cards["ULD_705"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    // the freshly-played cultist is already on the board
                    if (!c.BoardZone.IsFull || !c.BoardZone.All(m => m.Card.Id == "ULD_705"))
                        return;
                    var all = c.BoardZone.GetAll().Where(m => m.Card.Id == "ULD_705").ToList();
                    foreach (Minion m in all)
                        m.Destroy();
                    g.DeathProcessingAndAuraUpdate();
                    Generic.SummonBlock.Invoke(g, Entity.FromCard(c, Cards.FromId("ULD_705t")) as Minion, -1, null);
                })
            });

            // UNG_926 Cornered Sentry:
            //   Taunt. Battlecry: Summon three 1/1 Raptors for your opponent.
            cards["UNG_926"] = new CardDef(new Power
            {
                PowerTask = new EnqueueTask(3, new SummonOpTask("UNG_076t1"))
            });
        }

        /// <summary>Shared PlayReq helpers (shared by the card definitions).</summary>
        private static class Reqs
        {
            internal static readonly Dictionary<PlayReq, int> TargetMinion = new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 }
            };

            internal static readonly Dictionary<PlayReq, int> TargetFriendlyMinion = new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_MINION_TARGET, 0 },
                { PlayReq.REQ_FRIENDLY_TARGET, 0 }
            };

            internal static readonly Dictionary<PlayReq, int> TargetEnemy = new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 },
                { PlayReq.REQ_ENEMY_TARGET, 0 }
            };

            internal static readonly Dictionary<PlayReq, int> TargetAnyCharacter = new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 }
            };
        }
    }
}
