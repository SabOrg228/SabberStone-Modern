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
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
    public static class CombatCardsGen
    {
        // Local engine state: tag-backed so Controller cloning and hashing retain it.
        internal const GameTag LastUndeadDeathTurn = (GameTag)90001;
        internal const GameTag LastCompletedUndeadOwnerTurn = (GameTag)90002;

        public static void AddAll(IDictionary<string, CardDef> cards)
        {
            foreach (string id in new[] {"DRG_061", "DRG_065", "JAIL_942", "TTN_931", "ULD_193", "ULD_194", "ULD_450", "VAN_CS2_033", "DMF_070", "DEEP_016", "CAP_800", "TLC_468t1", "TLC_468t2"})
                cards[id] = new CardDef();
            cards["EDR_110"] = new CardDef(new Power { DeathrattleTask = new CustomTask((g,c,s,t,st) =>
            {
                Minion[] enemies = c.Opponent.BoardZone.Where(m => !m.ToBeDestroyed && !m.Untouchable).ToArray();
                if (enemies.Length > 0) enemies[g.Random.Next(enemies.Length)].TakeDamage((IPlayable)s, 1);
            }) });
            cards["RLK_529"] = Target(new Power {
                TargetingCondition = new SelfCondition(p => p.Controller[LastUndeadDeathTurn] > p.Controller[LastCompletedUndeadOwnerTurn]),
                PowerTask = new CustomTask((g,c,s,t,st) =>
            {
                if (t is Minion m && c[LastUndeadDeathTurn] > c[LastCompletedUndeadOwnerTurn])
                    m.TakeDamage((IPlayable)s, 1);
            }) }, optional: true);
            cards["TLC_468"] = new CardDef(new Power { DeathrattleTask = new CustomTask((g,c,s,t,st) =>
            {
                Summon(c, "TLC_468t1", s); Summon(c, "TLC_468t2", s);
            }) });
            cards["TOY_517"] = new CardDef(new Power { PowerTask = new CustomTask((g,c,s,t,st) =>
            {
                IPlayable[] pool = c.DeckZone.Where(p => p.Card.Type == CardType.MINION && p.Card.Rush).ToArray();
                if (pool.Length > 0) Generic.Draw(c, pool[g.Random.Next(pool.Length)]);
            }) });
            cards["WW_300"] = new CardDef(new Power { Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
            {
                TriggerSource = TriggerSource.OP_MINIONS,
                SingleTask = new CustomTask((g,c,s,t,st) =>
                {
                    if (s is Minion spider && g.CurrentEventData?.EventSource is Minion target && target.Zone == c.Opponent.BoardZone && !target.ToBeDestroyed)
                        Generic.AttackBlock.Invoke(c, spider, target, true, true);
                })
            } });
            foreach (string id in new[] { "BT_072", "CORE_BT_072" })
                cards[id] = Target(new Power { PowerTask = new CustomTask((g,c,s,t,st) =>
                {
                    if (t is ICharacter target) target.IsFrozen = true;
                    Summon(c, "CS2_033", s); Summon(c, "CS2_033", s);
                }) }, minion: false, enemy: true);
            cards["DEEP_032"] = Target(new Power { PowerTask = new CustomTask((g,c,s,t,st) =>
            {
                if (!(t is Minion target)) return;
                Minion[] frozen = target.Controller.BoardZone.Where(m => Math.Abs(m.ZonePosition - target.ZonePosition) <= 1).ToArray();
                foreach (Minion m in frozen) m.IsFrozen = true;
                c.Hero.TakeDamage((IPlayable)s, frozen.Length);
            }) });
            cards["CAP_803"] = new CardDef(new Power { DeathrattleTask = new CustomTask((g,c,s,t,st) =>
            {
                int excess = Math.Max(0, 3 - c.Hero.Damage);
                c.Hero.TakeHeal((IPlayable)s, 3);
                if (excess == 0) return;
                ICharacter[] enemies = c.Opponent.BoardZone.Cast<ICharacter>().Concat(new[] {c.Opponent.Hero}).Where(p => !p.ToBeDestroyed).ToArray();
                if (enemies.Length > 0) enemies[g.Random.Next(enemies.Length)].TakeDamage((IPlayable)s, excess);
            }) });
            cards["GDB_468"] = new CardDef(new Power { DeathrattleTask = new CustomTask((g,c,s,t,st) =>
            {
                Minion[] pool = c.GraveyardZone.OfType<Minion>().Where(m => m.Card.Id != s.Card.Id && m.Card.Deathrattle).ToArray();
                // The card itself, not its id: a composed (Assemble) minion's card is not in the card table.
                if (pool.Length > 0) Summon(c, pool[g.Random.Next(pool.Length)].Card, s);
            }) });
            var invincible = new CustomTask((g,c,s,t,st) =>
            {
                Minion[] pool = c.BoardZone.Where(m => m != s && m.Card.IsRace(Race.UNDEAD) && !m.ToBeDestroyed).ToArray();
                if (pool.Length == 0) return;
                Minion ally = pool[g.Random.Next(pool.Length)];
                Effects.Attack_N(5).ApplyTo(ally); Effects.Health_N(5).ApplyTo(ally); ally.HasTaunt = true;
            });
            cards["RLK_592"] = new CardDef(new Power { PowerTask = invincible, DeathrattleTask = invincible });
        }

        private static CardDef Target(Power power, bool minion = true, bool enemy = false, bool optional = false)
        {
            var req = new Dictionary<PlayReq,int> {{optional ? PlayReq.REQ_TARGET_IF_AVAILABLE : PlayReq.REQ_TARGET_TO_PLAY, 0}};
            if (minion) req[PlayReq.REQ_MINION_TARGET] = 0;
            if (enemy) req[PlayReq.REQ_ENEMY_TARGET] = 0;
            return new CardDef(req, power);
        }
        internal static Minion CreateEnchantedReborn(Minion original)
        {
            var reborn = (Minion)Entity.FromCard(original.Controller, original.Card,
                new EntityData { [GameTag.HAS_BEEN_REBORN] = 1 });
            original.CopyInternalAttributes(reborn);
            reborn.Damage = 0;
            reborn.NumAttacksThisTurn = 0;
            reborn.Poisonous = original.Poisonous;
            reborn.HasDivineShield = original.HasDivineShield;
            reborn.HasWindfury = original.HasWindfury;
            reborn.HasLifeSteal = original.HasLifeSteal;
            reborn.HasDeathrattle = original.HasDeathrattle;
            reborn.IsRush = original.IsRush;
            if (original.AppliedEnchantments != null)
                foreach (Enchantment e in original.AppliedEnchantments.Where(e => e.Creator.Power?.Aura == null))
                {
                    Enchantment copy = Enchantment.GetInstance(original.Controller, e.Creator, reborn, e.Card,
                        e[GameTag.TAG_SCRIPT_DATA_NUM_1], e[GameTag.TAG_SCRIPT_DATA_NUM_2]);
                    copy.CapturedCard = e.CapturedCard;
                    copy.CapturedDeathrattleCard = e.CapturedDeathrattleCard;
                }
            foreach (var effect in original.Game.OneTurnEffects.Where(e => e.entityId == original.Id).ToArray())
                original.Game.OneTurnEffects.Add((reborn.Id, effect.effect));
            return reborn;
        }
        private static void Summon(Controller c, string id, IEntity source) => Summon(c, Cards.FromId(id), source);
        private static void Summon(Controller c, Card card, IEntity source)
        {
            if (!c.BoardZone.IsFull) Generic.SummonBlock.Invoke(c.Game, (Minion)Entity.FromCard(c, card), -1, source);
        }
    }
}
