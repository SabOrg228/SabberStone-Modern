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
using Bonus = SabberStoneCore.CardSets.Standard.BonusMechanics;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class SpaceCardsGen
    {
        private const GameTag LensCard = (GameTag)91630;
        private const GameTag LensChoice = (GameTag)91631;
        private const GameTag FutureCreatedAt = (GameTag)91632;
        private const GameTag SecondBonus = (GameTag)91633;

        private static CardDef Effect(Action<Game, Controller, IEntity, IPlayable, TaskStack> action) =>
            new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) => action(g, c, s, t, st)) });

        internal static int FireSpellDamage(Spell spell) => spell.Card[GameTag.SPELL_SCHOOL] != 2 ? 0 :
            M74.Row(spell.Controller).Where(m => !m.IsSilenced && !m.IsDead && !m.Untouchable)
                .Sum(m => m.AppliedEnchantments?.Count(e => e.Card.Id == "GDB_304e") ?? 0);

        private static Spell CapturedSpell(Location lens) => lens.Game.IdEntityDic.TryGetValue(lens[LensCard], out IPlayable spell) ? spell as Spell : null;
        internal static Card AbsorbedSpell(Location lens) => CapturedSpell(lens)?.Card;

        private static Spell CopySpell(Controller c, Spell source)
        {
            var tags = new EntityData((EntityData)source.NativeTags);
            tags.Remove(GameTag.ENTITY_ID);
            tags.Remove(GameTag.CONTROLLER);
            tags.Remove(GameTag.ZONE);
            tags.Remove(GameTag.ZONE_POSITION);
            tags.Remove(LightOfTheNewMoonCardsGen.ManualSpellInProgress);
            tags.Remove(LightOfTheNewMoonCardsGen.ManualSpellResolutions);
            tags.Remove(LightOfTheNewMoonCardsGen.TherazaneSpell);
            return (Spell)Entity.FromCard(c, source.Card, tags);
        }
        internal static bool LensNeedsTarget(Location lens)
        {
            Card spell = AbsorbedSpell(lens);
            return spell != null && (spell.RequiresTarget || spell.RequiresTargetIfAvailable &&
                spell.GetValidPlayTargets(lens.Controller).Any(t => !t.CantBeTargetedBySpells));
        }

        internal static bool LensCanTarget(Location lens, ICharacter target) =>
            target != null && !target.CantBeTargetedBySpells &&
            AbsorbedSpell(lens)?.GetValidPlayTargets(lens.Controller).Contains(target) == true;

        private static Enchantment Future(Game g, Controller c, IEntity source, string id, int count = 1)
        {
            Enchantment marker = Enchantment.GetInstance(c, (IPlayable)source, c, Cards.FromId(id), count);
            marker[FutureCreatedAt] = g.NextOop;
            marker.Power.Trigger.Activate(marker);
            return marker;
        }

        private static CardDef FutureEffect(Action<Game, Controller, Enchantment, Minion> action, bool beforeBattlecry = true) =>
            new CardDef(new Power
            {
                Trigger = new Trigger(beforeBattlecry ? TriggerType.PLAY_MINION : TriggerType.AFTER_PLAY_MINION)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (!(s is Enchantment marker) || !(t is Minion minion) || !minion.Card.IsRace(Race.DRAENEI)) return;
                        if (!beforeBattlecry && minion.OrderOfPlay < marker[FutureCreatedAt]) return;
                        action(g, c, marker, minion);
                        if (--marker[GameTag.TAG_SCRIPT_DATA_NUM_1] == 0) marker.Remove();
                    })
                }
            });

        internal static void OnReborn(Minion reborn)
        {
            if (reborn.Zone != reborn.Controller.BoardZone) return;
            foreach (Minion speaker in M74.Row(reborn.Controller).Where(m => m.Id != reborn.Id && m.Card.Id == "GDB_469" &&
                !m.IsSilenced && !m.IsDead && !m.Untouchable).ToArray())
                Generic.Copy(reborn.Controller, speaker, reborn, Zone.PLAY, copyNativeTags: true);
        }

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["GDB_304"] = Effect((g, c, s, t, st) =>
            {
                foreach (IPlayable elemental in c.DeckZone.Where(p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.ELEMENTAL)).ToArray())
                    M74.Enchant(g, s, elemental, "GDB_304e");
            });
            cards["GDB_304e"] = new CardDef(new Power
            {
                Enchant = new Enchant(new Effect((GameTag)91634, EffectOperator.ADD, 1))
            });
            cards["GDB_447"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (c.BoardZone.IsFull) return;
                    var lens = (Location)Entity.FromCard(c, Cards.FromId("GDB_136t"));
                    c.BoardZone.Add(lens, Math.Min(((Minion)s).LastBoardPosition, c.BoardZone.Count));
                })
            });
            cards["GDB_136t"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.AFTER_CAST)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    RemoveAfterTriggered = true,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        if (s is Location lens && t is Spell spell)
                        {
                            Spell captured = CopySpell(c, spell);
                            c.SetasideZone.Add(captured);
                            lens[LensCard] = captured.Id;
                            lens[LensChoice] = spell.LastCastChoice;
                            lens[GameTag.SPELLBURST] = 0;
                        }
                    })
                },
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (!(s is Location lens) || AbsorbedSpell(lens) == null) return;
                    Spell copy = CopySpell(c, CapturedSpell(lens));
                    Generic.CastSpell(c, g, copy, t as ICharacter, lens[LensChoice]);
                })
            });
            cards["GDB_450"] = Effect((g, c, s, t, st) =>
            {
                List<int> bonuses = Bonus.Pick(g, 2);
                foreach (int bonus in bonuses) Bonus.Give(s, bonus);
                Enchantment marker = Future(g, c, s, "GDB_450e");
                marker[GameTag.TAG_SCRIPT_DATA_NUM_2] = bonuses[0] + 1;
                marker[SecondBonus] = bonuses[1] + 1;
            });
            cards["GDB_450e"] = FutureEffect((g, c, marker, minion) =>
            {
                Bonus.Give(minion, marker[GameTag.TAG_SCRIPT_DATA_NUM_2] - 1);
                Bonus.Give(minion, marker[SecondBonus] - 1);
            });
            cards["GDB_455"] = Effect((g, c, s, t, st) => Future(g, c, s, "GDB_455e", 2));
            cards["GDB_455e"] = FutureEffect((g, c, marker, minion) =>
            {
                if (minion.Zone == c.BoardZone && !minion.IsDead) Generic.Copy(c, marker, minion, Zone.PLAY);
            }, false);
            cards["GDB_465"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_UNDAMAGED_TARGET, 0 }
            }, new Power
            {
                PowerTask = new DamageTask(5, EntityType.TARGET, true),
                Aura = new AdaptiveCostEffect(p => 1, EffectOperator.SET,
                    new SelfCondition(p => StarshipMechanics.Construction(p.Controller) != null))
            });
            cards["GDB_469"] = new CardDef();
            cards["GDB_471"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, st) =>
                    {
                        string[] crewmates = { "GDB_471t", "GDB_471t2", "GDB_471t3", "GDB_471t4", "GDB_471t5", "GDB_471t6", "GDB_471t7", "GDB_471t8" };
                        g.OnRandomHappened(true);
                        M64.AddCopy(c, s, Cards.FromId(crewmates[g.Random.Next(crewmates.Length)]));
                    })
                }
            });
            cards["GDB_720"] = Effect((g, c, s, t, st) => Future(g, c, s, "GDB_720e"));
            cards["GDB_720e"] = FutureEffect((g, c, marker, minion) => M74.Enchant(g, marker, minion, "GDB_720e1"));
            cards["GDB_720e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) });
            var commanderBuff = new CustomTask((g, c, s, t, st) =>
            {
                foreach (IPlayable minion in c.HandZone.Where(p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.DRAENEI)).ToArray())
                    M74.Enchant(g, s, minion, "GDB_722e");
            });
            cards["GDB_722"] = new CardDef(new Power { PowerTask = commanderBuff, DeathrattleTask = commanderBuff });
            cards["GDB_722e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) });
            cards["GDB_840"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    if (c.BoardZone.IsFull) return;
                    var beast = (Minion)Entity.FromCard(c, Cards.FromId("GDB_840t"));
                    Generic.SummonBlock(g, beast, Math.Min(((Minion)s).LastBoardPosition, c.BoardZone.Count), s);
                    if (beast.Zone != c.BoardZone || beast.IsDead) return;
                    ICharacter[] enemies = M74.Row(c.Opponent).Where(m => !m.IsDead && !m.Untouchable).Cast<ICharacter>()
                        .Concat(new[] { c.Opponent.Hero }).ToArray();
                    int health = enemies.Min(e => e.Health);
                    ICharacter enemy = M74.RandomOf(g, enemies.Where(e => e.Health == health).ToList());
                    new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(g, c, beast, enemy, st);
                })
            });
            cards["GDB_840t"] = new CardDef();
            cards["GDB_861"] = Effect((g, c, s, t, st) => Future(g, c, s, "GDB_861e"));
            cards["GDB_861e"] = FutureEffect((g, c, marker, minion) => M74.Enchant(g, marker, minion, "GDB_861e2"));
            cards["GDB_861e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2), Effects.Rush) });
            cards["GDB_877"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    var pod = (Minion)s;
                    bool onBoard = pod.Zone == c.BoardZone;
                    int position = onBoard ? pod.ZonePosition : pod.LastBoardPosition;
                    foreach (Minion adjacent in M74.Row(c).Where(m => m.Id != pod.Id &&
                        (onBoard ? Math.Abs(m.ZonePosition - position) == 1 : m.ZonePosition == position - 1 || m.ZonePosition == position)).ToArray())
                        M74.Enchant(g, s, adjacent, "GDB_877e");
                })
            });
            cards["GDB_877e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1), Effects.Rush) });
            cards["GDB_878"] = Effect((g, c, s, t, st) =>
            {
                foreach (Minion murloc in M74.Row(c).Where(m => m.Id != s.Id && m.Card.IsRace(Race.MURLOC)).ToArray())
                    M74.Enchant(g, s, murloc, "GDB_878e");
            });
            cards["GDB_878e"] = new CardDef(new Power { DeathrattleTask = new DrawTask(1) });
            cards["GDB_881"] = new CardDef(new Dictionary<PlayReq, int>
            {
                { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
            }, new Power
            {
                PowerTask = new CustomTask((g, c, s, t, st) =>
                {
                    new DamageTask(3, EntityType.TARGET, true).Process(g, c, s, t, st);
                    foreach (IPlayable combo in c.HandZone.Where(p => p.Card.Combo).ToArray())
                        Effects.ReduceCost(1).ApplyTo(combo);
                })
            });
            cards["GIFT_04"] = Effect((g, c, s, t, st) =>
                Generic.CreateChoiceCards(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND,
                    new[] { "RLK_015", "RLK_024", "RLK_057" }.Select(Cards.FromId).ToArray(),
                    TemporaryCardsGen.PickIsTemporary));
            cards["JAM_004"] = new CardDef();
        }
    }
}
