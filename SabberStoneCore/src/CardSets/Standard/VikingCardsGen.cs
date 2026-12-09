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
using M71 = SabberStoneCore.CardSets.Standard.CoreMechanics;
using L = SabberStoneCore.CardSets.Standard.LocationMechanics;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class VikingCardsGen
    {
        internal const GameTag RattlegoreDecay = (GameTag)91850;
        private const GameTag BeastsDied = (GameTag)91851;
        private static readonly string[] StarportPieces = { "SC_403a", "SC_403b", "SC_403c", "SC_403d", "SC_403f" };
        private static readonly string[] PterrordaxChoices = { "UNG_999t10", "UNG_999t5", "UNG_999t7" };

        private static CardDef Effect(Action<Game, Controller, IEntity, IPlayable, TaskStack> action) =>
            new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) => action(g, c, s, t, st)) });
        private static Trigger On(TriggerType type, TriggerSource source, Action<Game, Controller, IEntity, IPlayable, TaskStack> action) =>
            new Trigger(type) { TriggerSource = source, SingleTask = new CustomTask((g, c, s, t, st) => action(g, c, s, t, st)) };
        private static bool Live(Minion m) => !m.IsDead && !m.ToBeDestroyed && !m.Untouchable;
        private static Dictionary<PlayReq, int> MinionTarget(bool optional = false) => new Dictionary<PlayReq, int>
        { { optional ? PlayReq.REQ_TARGET_IF_AVAILABLE : PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } };

        private static void Fireheart(Game g, Controller c, IEntity source)
        {
            M63.Discover(card => card.Type == CardType.SPELL && card.Cost >= 1,
                afterPick: new CustomTask((gg, cc, ss, selected, stack) =>
                {
                    if (selected?.Zone != cc.HandZone) return;
                    Enchantment marker = Enchantment.GetInstance(cc, (IPlayable)ss, cc, Cards.FromId("SCH_507e"), selected.Id);
                    marker.Power.Trigger.Activate(marker);
                })).Process(g, c, source, null);
        }

        internal static void OnTurnEnd(Controller c)
        {
            foreach (Enchantment e in c.AppliedEnchantments?.Where(e => e.Card.Id == "SCH_507e").ToArray() ?? Array.Empty<Enchantment>()) e.Remove();
        }

        internal static bool ReplaceTradeDraw(Game g, Controller c, IPlayable traded, ISimpleTask afterDraw)
        {
            if (!M74.Row(c).Any(m => m.Card.Id == "SW_045" && !m.IsSilenced && Live(m))) return false;
            var groups = c.DeckZone.GroupBy(p => p.Card.Id).Select(group => group.ToArray()).ToList();
            var offers = new List<IPlayable>();
            while (offers.Count < 3 && groups.Count > 0)
            {
                IPlayable[] group = M74.RandomOf(g, groups);
                groups.Remove(group);
                offers.Add(M74.RandomOf(g, group));
            }
            if (offers.Count == 0) return false;
            c.SetasideZone.Add(traded);
            Generic.CreateChoiceCards(c, traded, offers, ChoiceType.GENERAL, ChoiceAction.STACK, offers.Select(p => p.Card).ToArray(),
                new CustomTask((gg, cc, ss, selected, stack) =>
                {
                    IPlayable original = stack.Playables.FirstOrDefault(p => p.Card == selected.Card && p.Zone == cc.DeckZone);
                    if (original == null) return;
                    cc[(GameTag)90023] = gg.Turn;
                    QuestCardsGen.OnDiscover(gg, cc);
                    IPlayable tradeSource = (IPlayable)ss;
                    if (tradeSource.Zone == cc.SetasideZone) cc.SetasideZone.Remove(tradeSource);
                    IPlayable drawn = Generic.Draw(cc, original, tradeSource);
                    MovementOfEnvyCardsGen.OnDiscovered(gg, cc, drawn);
                    afterDraw.Process(gg, cc, ss, null);
                }));
            return true;
        }

        internal static bool ReplaceNatureDamage(IPlayable source, Character target, int damage)
        {
            if (damage <= 0 || !(source is Spell spell) || !(target is Minion rook) ||
                rook.Card.Id != "TIME_217" || rook.IsSilenced || !Live(rook) || spell.Controller != rook.Controller ||
                spell.Card[GameTag.SPELL_SCHOOL] != 4) return false;
            M63.Summon(rook.Game, rook.Controller, rook, M63.RandomCard(rook.Game, p => p.Type == CardType.MINION && p.Cost == 5));
            return true;
        }

        private static void Jandice(Game g, Controller c, IEntity source)
        {
            var summoned = new List<Minion>();
            for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
            {
                Card card = M63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 5);
                if (card == null) break;
                var minion = (Minion)Entity.FromCard(c, card);
                Generic.SummonBlock(g, minion, -1, source);
                summoned.Add(minion);
            }
            M71.ChooseEntities(c, source, summoned.Where(m => m.Zone == c.BoardZone && !m.IsDead), new AddEnchantmentTask("SCH_351e", EntityType.TARGET));
        }

        private static void Lothar(Game g, Controller c, IEntity source)
        {
            if (!(source is Minion attacker) || !Live(attacker)) return;
            Minion target = M74.RandomOf(g, M74.Row(c.Opponent).Where(Live).ToArray());
            if (target == null) return;
            Generic.AttackBlock(c, attacker, target, true, false);
            c.NumOptionsPlayedThisTurn--;
            if (target.IsDead && Live(attacker)) M74.Enchant(g, source, attacker, "SW_024e");
        }

        private static void Courier(Game g, Controller c, IEntity source)
        {
            Spell[] spells = c.HandZone.OfType<Spell>().ToArray();
            if (spells.Length == 0) return;
            int max = spells.Max(p => p.Cost);
            Spell spell = M74.RandomOf(g, spells.Where(p => p.Cost == max).ToArray());
            c.HandZone.Remove(spell);
            c.SetasideZone.Add(spell);
            ICharacter target = spell.GetRandomValidTarget();
            if (target == null && spell.Card.RequiresTarget) { c.GraveyardZone.Add(c.SetasideZone.Remove(spell)); return; }
            c.SetasideZone.Remove(spell);
            Generic.CastSpell(c, g, spell, target, spell.Card.ChooseOne ? g.Random.Next(1, 3) : 0);
        }

        private static void Informant(Game g, Controller c, IEntity source)
        {
            if (c.Opponent.HandZone.Count == 0) return;
            IPlayable rightmost = c.Opponent.HandZone[c.Opponent.HandZone.Count - 1];
            Generic.CreateChoiceCards(c, source, new[] { rightmost }, ChoiceType.GENERAL, ChoiceAction.STACK,
                new[] { rightmost.Card, Cards.FromId("TIME_036t") }, new CustomTask((gg, cc, ss, picked, stack) =>
                {
                    IPlayable original = stack.Playables.First(p => p.Zone == cc.Opponent.HandZone);
                    if (original.Zone != cc.Opponent.HandZone) return;
                    if (picked.Card.Id == "TIME_036t") M74.Enchant(gg, ss, original, "TIME_036e");
                    else Generic.Copy(cc, ss, original, Zone.HAND, copyNativeTags: true);
                }));
        }

        private static void Silvermoon(Game g, Controller c, Location location)
        {
            Minion[] enemies = M74.Row(c.Opponent).Where(Live).ToArray();
            Minion target = location.Card.Id == "TIME_810t2" && enemies.Length > 0
                ? M74.RandomOf(g, enemies.Where(m => m.Health == enemies.Min(n => n.Health)).ToArray())
                : M74.RandomOf(g, enemies);
            bool excess = location.Card.Id != "TIME_810";
            if (target != null)
            {
                int amount = target.HasDivineShield || target.IsImmune ? 0 : Math.Max(0, 5 - target.Health);
                Generic.DamageCharFunc(location, target, 5, false);
                if (excess && amount > 0) Generic.DamageCharFunc(location, c.Opponent.Hero, amount, false);
            }
            if (location.Card.Id == "TIME_810") Generic.ChangeEntityBlock(c, location, Cards.FromId("TIME_810t1"), false);
            else if (location.Card.Id == "TIME_810t1") Generic.ChangeEntityBlock(c, location, Cards.FromId("TIME_810t2"), false);
        }

        private static void Shapeshift(Game g, Controller c, IPlayable source)
        {
            if (source.Zone != c.HandZone) return;
            // A Location derives from Minion in the engine but is not "a minion in the opponent's hand".
            Minion picked = M74.RandomOf(g, c.Opponent.HandZone.OfType<Minion>()
                .Where(m => !(m is Location)).ToArray());
            if (picked == null) return;
            IPlayable shifted = Generic.ChangeEntityBlock(c, source, picked.Card, true);
            // A type-preserving change returns the same instance; keep the enchantment on the live card.
            if (shifted != null && shifted.Zone == c.HandZone)
                M74.Enchant(g, shifted, shifted, "TIME_876e");
        }

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["SCH_273"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.TURN_END, TriggerSource.FRIENDLY, (g, c, s, t, st) =>
                {
                    foreach (ICharacter target in M74.Row(c.Opponent).Where(Live).Cast<ICharacter>().Concat(new[] { c.Opponent.Hero }).ToArray())
                        Generic.DamageCharFunc((IPlayable)s, target, 1 + c.CurrentSpellPower, false);
                })
            });
            var deathrattle = new SelfCondition(p => p.Card.Type == CardType.MINION && p.Card.Deathrattle);
            cards["SCH_300"] = new CardDef(new Power
            {
                PowerTask = ComplexTask.Create(M63.Discover(p => p.Type == CardType.MINION && p.Deathrattle),
                    new AddEnchantmentTask("SCH_300e", EntityType.CONTROLLER))
            });
            cards["SCH_300e"] = new CardDef(new Power
            {
                Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Condition = deathrattle, RemoveTrigger = (TriggerType.PLAY_MINION, deathrattle) }
            });
            cards["SCH_343"] = Effect((g, c, s, t, st) =>
            {
                IPlayable fragment = c.DeckZone.FirstOrDefault(p => p.Card.Id == "SCH_307t");
                if (fragment == null) return;
                c.GraveyardZone.Add(c.DeckZone.Remove(fragment));
                M74.Enchant(g, s, s, "SCH_343e");
            });
            cards["SCH_343e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3), Effects.Health_N(3)) });
            cards["SCH_351"] = Effect((g, c, s, t, st) => Jandice(g, c, s));
            cards["SCH_351e"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.TAKE_DAMAGE, TriggerSource.ENCHANTMENT_TARGET, (g, c, s, t, st) =>
                { if (s is Enchantment e && e.Target is Minion m) m.Destroy(); })
            });
            cards["SCH_354"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.TURN_END, TriggerSource.FRIENDLY, (g, c, s, t, st) =>
                {
                    foreach (Minion target in M74.Row(c.Opponent).Where(Live).ToArray())
                    {
                        int attack = Math.Min(1, target.AttackDamage);
                        Effects.Attack_N(-attack).ApplyTo(target); Effects.Health_N(-1).ApplyTo(target);
                        Effects.Attack_N(attack).ApplyTo(s); Effects.Health_N(1).ApplyTo(s);
                    }
                })
            });
            cards["SCH_425"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.ATTACK, TriggerSource.SELF, (g, c, s, t, st) => M74.Enchant(g, s, c.Hero.Weapon, "SCH_425e"))
            });
            cards["SCH_425e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1)) });
            cards["SCH_507"] = Effect((g, c, s, t, st) => Fireheart(g, c, s));
            cards["SCH_507e"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.AFTER_CAST, TriggerSource.FRIENDLY, (g, c, s, t, st) =>
                {
                    if (!(s is Enchantment marker) || t?.Id != marker[GameTag.TAG_SCRIPT_DATA_NUM_1]) return;
                    marker.Remove(); Fireheart(g, c, marker.Creator);
                })
            });
            cards["SCH_512"] = cards["CORE_SCH_512"];
            var coerceReqs = MinionTarget(); coerceReqs[PlayReq.REQ_DAMAGED_TARGET_UNLESS_COMBO] = 0;
            cards["SCH_521"] = new CardDef(coerceReqs, new Power { PowerTask = new DestroyTask(EntityType.TARGET), ComboTask = new DestroyTask(EntityType.TARGET) });
            cards["SCH_535"] = new CardDef(new Power { PowerTask = new DamageTask(3, EntityType.ALLMINIONS, true) });
            cards["SCH_610"] = Effect((g, c, s, t, st) =>
            {
                for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
                {
                    Minion beast = M74.RandomOf(g, c.DeckZone.OfType<Minion>().Where(p => p.Card.IsRace(Race.BEAST) && p.Cost <= 5).ToArray());
                    if (beast == null) break;
                    c.DeckZone.Remove(beast);
                    Effects.Rush.ApplyTo(beast);
                    Generic.SummonBlock(g, beast, -1, s);
                }
            });
            cards["SCH_621"] = new CardDef(new Power
            {
                DeathrattleTask = new CustomTask((g, c, s, t, st) =>
                {
                    int decay = s[RattlegoreDecay] + 1;
                    if (c.BoardZone.IsFull || s.Card.Health <= decay) return;
                    var next = (Minion)Entity.FromCard(c, s.Card);
                    next[RattlegoreDecay] = decay;
                    Effects.Attack_N(-decay).ApplyTo(next); Effects.Health_N(-decay).ApplyTo(next);
                    Generic.SummonBlock(g, next, Math.Min(((Minion)s).LastBoardPosition, c.BoardZone.Count), s);
                })
            });
            ISimpleTask yamato = new CustomTask((g, c, s, t, st) => M74.RandomOf(g, M74.Row(c.Opponent).Where(Live).ToArray())?.Destroy());
            cards["SC_406"] = new CardDef(new Power { PowerTask = yamato });
            cards["SC_406e"] = new CardDef(new Power { PowerTask = yamato });
            cards["SC_410"] = Effect((g, c, s, t, st) =>
            {
                for (int i = 0; i < 2; i++) M74.DrawWhere(g, c, p => p.Card[(GameTag)3458] > 0);
                M63.Summon(g, c, s, Cards.FromId(M74.RandomOf(g, StarportPieces)));
            });
            cards["SW_024"] = new CardDef(new Power { Trigger = On(TriggerType.TURN_END, TriggerSource.FRIENDLY, (g, c, s, t, st) => Lothar(g, c, s)) });
            cards["SW_024e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(3), Effects.Health_N(3)) });
            cards["SW_035"] = Effect((g, c, s, t, st) =>
            {
                int cost = Math.Min(10, 1 + c.PlayHistory.Count(e => e.SourceCard.HasOverload));
                Card[] options = M64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.Cost == cost, true);
                if (options.Length > 0) Generic.CreateChoiceCards(c, s, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, options, null);
            });
            cards["SW_045"] = new CardDef();
            cards["SW_057"] = new CardDef(new Power { Aura = new AdaptiveEffect(new SelfCondition(p => p.Controller.HandZone.Count < 8), GameTag.CANT_ATTACK) });
            cards["SW_109"] = Effect((g, c, s, t, st) => Courier(g, c, s));
            cards["SW_315"] = Effect((g, c, s, t, st) =>
            {
                M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION);
                foreach (Minion minion in c.HandZone.OfType<Minion>().ToArray()) M74.Enchant(g, s, minion, "SW_315e");
            });
            cards["SW_315e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1)) });
            cards["SW_419"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.AFTER_PLAY_MINION, TriggerSource.FRIENDLY, (g, c, s, t, st) =>
                { if (t is Minion minion && minion != s && Live(minion) && ((Playable)minion).PlayedCost <= 2 && !c.BoardZone.IsFull) Generic.Copy(c, s, minion, Zone.PLAY, copyNativeTags: true); })
            });
            cards["SW_432"] = new CardDef(MinionTarget(), new Power { PowerTask = new AddEnchantmentTask("SW_432e", EntityType.TARGET) });
            cards["SW_432e"] = new CardDef(new Power
            { Enchant = new Enchant(Effects.Attack_N(4), Effects.Health_N(2), Effects.Rush), DeathrattleTask = new SummonTask("SW_432t") });
            cards["SW_432t"] = new CardDef();
            cards["SW_437"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("SW_437e", EntityType.MINIONS) });
            cards["SW_437e"] = new CardDef(new Power { DeathrattleTask = new DrawTask(1) });
            cards["SW_445"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.AFTER_CAST, TriggerSource.FRIENDLY, (g, c, s, t, st) =>
                {
                    if (t?.Card[GameTag.SPELL_SCHOOL] != 6) return;
                    Generic.DamageCharFunc((IPlayable)s, c.Hero, 2, false);
                    Generic.DamageCharFunc((IPlayable)s, c.Opponent.Hero, 2, false);
                })
            });
            cards["SW_457"] = new CardDef(new Power
            {
                Trigger = On(TriggerType.DEATH, TriggerSource.FRIENDLY, (g, c, s, t, st) =>
                {
                    if (t?.Card.Type != CardType.MINION || !t.Card.IsRace(Race.BEAST) || ++s[BeastsDied] < 3) return;
                    s[BeastsDied] = 0;
                    IPlayable beast = M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.BEAST));
                    if (beast?.Zone == c.HandZone) M74.Enchant(g, s, beast, "SW_457e");
                    ((Weapon)s).Damage++;
                })
            });
            cards["SW_457e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1)) });
            cards["TID_716"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 } }, new Power
            { PowerTask = ComplexTask.Create(new DamageTask(5, EntityType.TARGET), new ArmorTask(8)) });
            cards["TIME_036"] = Effect((g, c, s, t, st) => Informant(g, c, s));
            cards["TIME_036t"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_LITERALLY_UNPLAYABLE, 0 } });
            cards["TIME_036e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AddCost(2)) });
            cards["TIME_042"] = new CardDef(new Power { PowerTask = ComplexTask.Create(new DiscardTask(EntityType.HAND), new AddCardTo("TIME_042t", EntityType.HAND)) });
            cards["TIME_042t"] = new CardDef(MinionTarget(), new Power
            { PowerTask = ComplexTask.Create(new AddCardTo("TIME_042t", EntityType.HAND), new AddEnchantmentTask("TIME_042te", EntityType.TARGET)) });
            cards["TIME_042te"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(1)) });
            cards["TIME_217"] = new CardDef();
            foreach (string id in new[] { "TIME_810", "TIME_810t1", "TIME_810t2" })
            {
                M64.UntargetedLocations.Add(id);
                cards[id] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) => Silvermoon(g, c, (Location)s)) });
            }
            cards["TIME_870"] = Effect((g, c, s, t, st) =>
            {
                if (!c.BoardZone.IsFull)
                {
                    Minion minion = M74.RandomOf(g, c.DeckZone.OfType<Minion>().ToArray());
                    if (minion != null) { c.DeckZone.Remove(minion); Generic.SummonBlock(g, minion, -1, s); }
                }
                M63.Summon(g, c.Opponent, s, Cards.FromId("TIME_870t"));
            });
            cards["TIME_870t"] = new CardDef();
            cards["TIME_876"] = new CardDef(new Power
            {
                Trigger = new Trigger(TriggerType.TURN_START) { TriggerActivation = TriggerActivation.HAND, TriggerSource = TriggerSource.FRIENDLY,
                    SingleTask = new CustomTask((g, c, s, t, st) => Shapeshift(g, c, (IPlayable)s)) }
            });
            cards["TIME_876e"] = new CardDef(new Power
            {
                Enchant = new Enchant(GameTag.SHIFTING_MINION, EffectOperator.SET, 1) { RemoveWhenPlayed = true },
                Trigger = On(TriggerType.TURN_START, TriggerSource.FRIENDLY, (g, c, s, t, st) =>
                { if (s is Enchantment e && e.Target is IPlayable card) Shapeshift(g, c, card); })
            });
            cards["TLC_246"] = Effect((g, c, s, t, st) => Generic.CreateChoiceCards(c, s, new[] { (IPlayable)s }, ChoiceType.GENERAL,
                ChoiceAction.ADAPT, PterrordaxChoices.Select(Cards.FromId).ToArray(), null));
            cards["TLC_257"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("TLC_257e1", EntityType.CONTROLLER) });
        }
    }
}
