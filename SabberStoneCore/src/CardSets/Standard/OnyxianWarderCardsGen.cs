// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;
using L = SabberStoneCore.CardSets.Standard.LocationMechanics;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class OnyxianWarderCardsGen
    {
        private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
        {
            { PlayReq.REQ_TARGET_TO_PLAY, 0 },
            { PlayReq.REQ_MINION_TARGET, 0 }
        };

        private static readonly Dictionary<PlayReq, int> CharacterTarget = new Dictionary<PlayReq, int>
        {
            { PlayReq.REQ_TARGET_TO_PLAY, 0 }
        };

        private static CardDef Effect(Action<Game, Controller, IEntity, IPlayable, TaskStack> action) =>
            new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) => action(g, c, s, t, st)) });

        private static Trigger On(TriggerType type, TriggerSource source,
            Action<Game, Controller, IEntity, IPlayable, TaskStack> action) =>
            new Trigger(type)
            {
                TriggerSource = source,
                SingleTask = new CustomTask((g, c, s, t, st) => action(g, c, s, t, st))
            };

        private static Minion Summon(Game g, Controller c, IEntity source, string id, int attack = -1, int health = -1)
        {
            if (c.BoardZone.IsFull)
                return null;
            Minion minion = (Minion)Entity.FromCard(c, Cards.FromId(id));
            if (attack >= 0)
            {
                minion[GameTag.ATK] = attack;
                minion[GameTag.HEALTH] = health;
            }
            Generic.SummonBlock.Invoke(g, minion, -1, source);
            return minion;
        }

        private static bool UndeadDiedAfterLastTurn(Controller c) =>
            c[CombatCardsGen.LastUndeadDeathTurn] > c[CombatCardsGen.LastCompletedUndeadOwnerTurn];

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["ONY_001"] = Effect((g, c, s, t, st) =>
            {
                if (!c.HandZone.Any(p => p.Card.IsRace(Race.DRAGON)))
                    return;
                for (int i = 0; i < 2; i++)
                {
                    Minion whelp = Summon(g, c, s, "ONY_001t");
                    if (whelp != null)
                        whelp.IsRush = true;
                }
            });

            cards["ONY_009"] = Effect((g, c, s, t, st) =>
            {
                IPlayable beast = M74.RandomOf(g, c.DeckZone
                    .Where(p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.BEAST) && p.Cost <= 5)
                    .ToList());
                if (!(beast is Minion minion))
                    return;
                c.DeckZone.Remove(minion);
                Generic.SummonBlock.Invoke(g, minion, -1, s);
            });

            cards["ONY_012"] = new CardDef(MinionTarget, new Power
            {
                PowerTask = new AddEnchantmentTask("ONY_012e", EntityType.TARGET)
            });
            cards["ONY_012e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2),
                    new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1)),
                DeathrattleTask = new SummonTask("ONY_012t", SummonSide.DEATHRATTLE)
            });

            cards["ONY_017"] = Effect((g, c, s, t, st) =>
            {
                IPlayable drawn = M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION);
                if (drawn?.Card.IsRace(Race.DRAGON) != true)
                    return;
                for (int i = 0; i < 2; i++)
                {
                    Minion whelp = Summon(g, c, s, "ONY_001t");
                    if (whelp != null)
                        whelp.IsRush = true;
                }
            });

            cards["ONY_036"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    Condition = new SelfCondition(p => p is Playable played && played.WasOutcast),
                    SingleTask = new DrawTask()
                }
            });

            cards["REV_248"] = new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("REV_248e", EntityType.TARGET),
                    new CustomTask((g, c, s, t, st) =>
                    {
                        if (!(t is Minion target) || c.BoardZone.IsFull)
                            return;
                        Minion copy = Summon(g, c, s, "REV_248t", target.AttackDamage, target.Health);
                        if (copy != null)
                            copy.HasTaunt = true;
                    }))
            });
            cards["REV_248e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) });

            L.Targets("REV_362", L.IsFriendlyMinion);
            cards["REV_362"] = Effect((g, c, s, t, st) =>
            {
                if (!(t is Minion minion))
                    return;
                M74.Enchant(g, s, minion, "REV_362e");
                if (minion.Card.IsRace(Race.BEAST))
                    minion.IsRush = true;
            });
            cards["REV_362e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) });

            cards["REV_365"] = Effect((g, c, s, t, st) =>
            {
                Func<Card, bool> druidSpell = p => p.Type == CardType.SPELL && Cards.IsClassCard(p, CardClass.DRUID) && !p.IsQuest && Cards.CanGenerate(p);
                CastRandomSpellTask cast = new CastRandomSpellTask(druidSpell);
                for (int i = 0; i < 8; i++)
                    cast.Process(g, c, s, null, st);
            });

            cards["REV_372"] = Effect((g, c, s, t, st) =>
            {
                int deaths = c.NumFriendlyMinionsThatDiedThisTurn + c.Opponent.NumFriendlyMinionsThatDiedThisTurn;
                Summon(g, c, s, "REV_372t");
                if (deaths > 0)
                    Summon(g, c, s, "REV_372t");
            });

            cards["REV_510"] = new CardDef(new Power
            {
                PowerTask = new DiscardTask(EntityType.HAND),
                DeathrattleTask = new DrawTask(3)
            });

            cards["REV_921"] = new CardDef(new Power
            {
                PowerTask = new AddEnchantmentTask("REV_921e", EntityType.CONTROLLER)
            });
            cards["REV_921e"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.BOARD, Effects.Attack_N(2))
                {
                    Condition = SelfCondition.IsRace(Race.TOTEM)
                }
            });

            cards["REV_924"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(
                    new TransformMinionTask(EntityType.OP_MINIONS, -1),
                    new TransformMinionTask(EntityType.MINIONS, 1))
            });

            cards["REV_931"] = Effect((g, c, s, t, st) =>
            {
                for (int i = 0; i < 3 && !c.DeckZone.IsEmpty; i++)
                {
                    IPlayable own = M74.RandomOf(g, c.DeckZone.ToArray());
                    IPlayable opponent = M74.RandomOf(g, c.Opponent.DeckZone.ToArray());
                    Generic.RevealCardBlock((IPlayable)s, own);
                    if (opponent != null) Generic.RevealCardBlock((IPlayable)s, opponent);
                    if (own.Cost > (opponent?.Cost ?? -1))
                        Generic.Draw(c, own);
                }
            });

            cards["REV_934"] = Effect((g, c, s, t, st) =>
            {
                if (!(s is Minion olgra))
                    return;
                int damaged = c.BoardZone.Concat(c.Opponent.BoardZone)
                    .Count(m => m.Damage > 0);
                if (damaged > 0)
                    Effects.AttackHealth_N(damaged).ToList().ForEach(effect => effect.ApplyTo(olgra));
                foreach (ICharacter enemy in M74.Row(c.Opponent).Cast<ICharacter>().Append(c.Opponent.Hero).ToArray())
                {
                    if (olgra.IsDead || olgra.ToBeDestroyed || enemy.IsDead || enemy.ToBeDestroyed)
                        continue;
                    Generic.AttackBlock.Invoke(c, olgra, enemy, true, false);
                    c.NumOptionsPlayedThisTurn--;
                }
            });

            cards["REV_940"] = Effect((g, c, s, t, st) =>
            {
                int otherCards = Math.Min(9, Math.Max(0, c.NumCardsPlayedThisTurn - 1));
                new WeaponTask("REV_940t").Process(g, c, s, null, st);
                if (c.Hero.Weapon != null)
                    c.Hero.Weapon.AttackDamage += otherCards;
            });

            cards["REV_950"] = Effect((g, c, s, t, st) =>
            {
                for (int i = 0; i < 5; i++)
                {
                    Minion[] targets = M74.Row(c).Concat(M74.Row(c.Opponent))
                        .Where(m => !m.IsDead && !m.ToBeDestroyed && !m.Untouchable).ToArray();
                    Minion target = M74.RandomOf(g, targets);
                    if (target == null)
                        break;
                    if (target.Controller == c)
                        M74.Enchant(g, s, target, "REV_950e");
                    else
                        Generic.DamageCharFunc.Invoke((IPlayable)s, target, 2, true);
                }
            });
            cards["REV_950e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

            cards["REV_951"] = Effect((g, c, s, t, st) =>
            {
                if (c.DeckZone.Any(p => p.Card.Class == CardClass.NEUTRAL))
                    return;
                for (int i = 0; i < 3; i++)
                    M63.AddToHand(c, s, Cards.FromId("REV_951t"));
            });
            cards["REV_951t"] = Effect((g, c, s, t, st) =>
            {
                Card[] offers = M64.DiscoverChoices(g, c, p =>
                    p.Type == CardType.MINION && p.Rarity == Rarity.LEGENDARY &&
                    !Cards.IsClassOrNeutral(p, c.HeroClass), anyClass: true);
                if (offers.Length == 0)
                    return;
                Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
                    new AddEnchantmentTask("REV_951e", EntityType.TARGET));
            });
            cards["REV_951e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) });

            cards["RLK_123"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 } }, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (UndeadDiedAfterLastTurn(c) && t is ICharacter target)
                        Generic.DamageCharFunc((IPlayable)s, target, 2, false);
                })
            }) { TargetingAvailability = (c, card) => UndeadDiedAfterLastTurn(c) };

            cards["RLK_206"] = Effect((g, c, s, t, st) =>
            {
                IPlayable drawn = Generic.Draw(c);
                if (drawn == null || drawn.Card.Type == CardType.MINION)
                    return;
                ICharacter[] enemies = M74.Row(c.Opponent).Cast<ICharacter>()
                    .Append(c.Opponent.Hero)
                    .Where(ch => !ch.IsDead && !ch.ToBeDestroyed)
                    .ToArray();
                if (enemies.Length == 0) return;
                int lowest = enemies.Min(ch => ch.Health);
                ICharacter target = M74.RandomOf(g, enemies.Where(ch => ch.Health == lowest).ToArray());
                if (target != null)
                    Generic.DamageCharFunc.Invoke((IPlayable)s, target, 4, true);
            });

            cards["RLK_220"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.ATTACK, TriggerSource.SELF,
                    (g, c, s, t, st) => Generic.DamageCharFunc.Invoke((IPlayable)s, c.Opponent.Hero, 2, true))
            });

            cards["RLK_535"] = Effect((g, c, s, t, st) =>
            {
                for (int i = 0; i < 2 && c.HandZone.Count > 0; i++)
                {
                    IPlayable discard = M74.RandomOf(g, c.HandZone.ToList());
                    if (discard == null)
                        break;
                    Generic.DiscardBlock.Invoke(c, discard);
                }
            });

            cards["RLK_537"] = new CardDef(MinionTarget, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(t is Minion target))
                        return;
                    int attack = target.AttackDamage;
                    int health = target.Health;
                    target.ToBeDestroyed = true;
                    Minion[] undead = c.HandZone.OfType<Minion>().Where(m => m.IsRace(Race.UNDEAD)).ToArray();
                    Minion receiver = M74.RandomOf(g, undead);
                    if (receiver != null)
                        Generic.AddEnchantmentBlock(g, Cards.FromId("RLK_537e"), (IPlayable)s, receiver, attack, health);
                })
            });
            cards["RLK_537e"] = new CardDef(new Power
            {
                Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true }
            });

            cards["RLK_545"] = Effect((g, c, s, t, st) =>
            {
                foreach (IPlayable spell in c.HandZone.Where(p => p.Card.Type == CardType.SPELL).ToArray())
                {
                    int originalCost = spell.Cost;
                    Card[] pool = M63.FormatPool(g)
                        .Where(p => p.Type == CardType.SPELL && p.Cost == originalCost + 3).ToArray();
                    Card replacement = M74.RandomOf(g, pool);
                    if (replacement == null)
                        continue;
                    Generic.ChangeEntityBlock(c, spell, replacement, true);
                    spell.Cost = originalCost;
                }
            });

            cards["RLK_548"] = new CardDef(new Power { PowerTask = new AddCardTo("RLK_843", EntityType.HAND) });

            cards["RLK_571"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.TURN_END, TriggerSource.FRIENDLY, (g, c, s, t, st) =>
                {
                    string[] basics = FacelessLackeyCardsGen.BasicConcoctions;
                    Card concoction = Cards.FromId(basics[g.Random.Next(basics.Length)]);
                    g.OnRandomHappened(basics.Length > 1);
                    M63.AddToHand(c, s, concoction);
                })
            });

            cards["RLK_590"] = new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => Math.Max(0, p.Controller.HandZone.Count - 1)),
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    while (!c.HandZone.IsFull)
                    {
                        Card spell = M63.RandomCard(g, p => p.Type == CardType.SPELL);
                        if (spell == null)
                            break;
                        M63.AddToHand(c, s, spell);
                    }
                })
            });

            cards["RLK_600"] = Effect((g, c, s, t, st) =>
            {
                new WeaponTask("RLK_600t").Process(g, c, s, null, st);
                Minion target = M74.RandomOf(g, c.HandZone.OfType<Minion>().ToList());
                if (target != null)
                    M74.Enchant(g, s, target, "RLK_600e");
            });
            cards["RLK_600e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(4), Effects.Health_N(2)) });

            cards["RLK_650"] = new CardDef(new Power { DeathrattleTask = new SummonTask("RLK_650t", SummonSide.DEATHRATTLE) });
            cards["RLK_650t"] = new CardDef(new Power { DeathrattleTask = new SummonTask("RLK_650t2", SummonSide.DEATHRATTLE) });

            cards["RLK_654"] = new CardDef();
            cards["RLK_654a"] = new CardDef(new Power { PowerTask = new ArmorTask(12) });
            cards["RLK_654b"] = new CardDef(new Power { PowerTask = new SummonTask("RLK_654t", 2) });

            cards["RLK_655"] = new CardDef(MinionTarget, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(t is Minion target))
                        return;
                    Minion[] undead = M74.Row(c).Where(m => m.IsRace(Race.UNDEAD)).ToArray();
                    foreach (Minion minion in undead)
                    {
                        int attack = Math.Min(1, Math.Max(0, target.AttackDamage));
                        int health = Math.Min(1, Math.Max(0, target.Health));
                        Effects.Attack_N(-attack).ApplyTo(target);
                        Effects.Health_N(-health).ApplyTo(target);
                        Effects.Attack_N(attack).ApplyTo(minion);
                        Effects.Health_N(health).ApplyTo(minion);
                    }
                })
            });

            cards["RLK_815"] = Effect((g, c, s, t, st) =>
            {
                int damage = Generic.SpellDamageAmount((Spell)s, 2);
                if (UndeadDiedAfterLastTurn(c)) damage *= 2;
                new DamageTask(damage, EntityType.ENEMIES).Process(g, c, s, null, st);
            });

            cards["RLK_817"] = Effect((g, c, s, t, st) =>
                M64.DiscoverFromDeck(g, c, s, p => p.Card.Type == CardType.SPELL,
                    (g2, c2, s2, drawn) =>
                    {
                        if (drawn.Card[GameTag.SPELL_SCHOOL] == 1)
                            new Effect(M64.OwnSpellDamage, EffectOperator.ADD, 1).ApplyTo(drawn);
                    }));

            cards["RLK_820"] = Effect((g, c, s, t, st) =>
            {
                foreach (IPlayable spell in c.HandZone.Concat(c.DeckZone)
                    .Where(p => p.Card.Type == CardType.SPELL && p.Card[GameTag.SPELL_SCHOOL] == 1).ToArray())
                    new Effect(M64.OwnSpellDamage, EffectOperator.ADD, 1).ApplyTo(spell);
            });

            cards["RLK_829"] = new CardDef(new Power
            {
                Aura = new AdaptiveCostEffect(p => UndeadDiedAfterLastTurn(p.Controller) ? 3 : 0)
            });
            cards["RLK_829"].Power.PowerTask = new DrawTask(2);

            cards["SCH_136"] = new CardDef(MinionTarget, new Power
            {
                PowerTask = ComplexTask.Create(
                    new AddEnchantmentTask("SCH_136e", EntityType.TARGET),
                    new AddEnchantmentTask("SCH_136e2", EntityType.TARGET))
            });
            cards["SCH_136e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });
            cards["SCH_136e2"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    TriggerSource = TriggerSource.ALL,
                    RemoveAfterTriggered = true,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (s is Enchantment enchantment && enchantment.Target is Minion minion)
                            minion.Damage = 0;
                    })
                }
            });
        }
    }
}
