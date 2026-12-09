// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

namespace SabberStoneCore.Actions
{
    public static class StarshipMechanics
    {
        /// <summary>engine-only tag on a dead piece, the id of the Starship it was built into.</summary>
        private const GameTag ShipOf = (GameTag)97001;
        private const GameTag CopiedShipOf = (GameTag)97003;
        private const GameTag SuccessfulLaunches = (GameTag)124001;

        internal static int Launches(Controller controller) => controller[SuccessfulLaunches];

        /// <summary>Cards of the pieces built into <paramref name="ship"/>, in the order they died (Crew Transport).</summary>
        public static IEnumerable<Card> Pieces(Minion ship)
        {
            int originalId = ship[CopiedShipOf] > 0 ? ship[CopiedShipOf] : ship.Id;
            return ship.Controller.GraveyardZone.Where(p => p[ShipOf] == originalId)
                .OrderBy(p => p.Id).Select(p => p.Card).ToArray();
        }

        public static Minion Construction(Controller controller) => controller.BoardZone.GetAllIncludingDormant()
            .FirstOrDefault(m => m.Card[GameTag.STARSHIP] > 0 && m[GameTag.DORMANT] > 0);

        private static Card ShipCard(CardClass heroClass)
        {
            if (heroClass == CardClass.PALADIN || heroClass == CardClass.SHAMAN || heroClass == CardClass.WARRIOR)
                return Cards.FromId("SC_999t");
            string suffix;
            switch (heroClass)
            {
                case CardClass.DEATHKNIGHT: suffix = "4"; break;
                case CardClass.DEMONHUNTER: suffix = "5"; break;
                case CardClass.DRUID: suffix = "6"; break;
                case CardClass.HUNTER: suffix = "7"; break;
                case CardClass.ROGUE: suffix = "8"; break;
                case CardClass.WARLOCK: suffix = "9"; break;
                default: suffix = "2"; break;
            }
            return Cards.FromId("GDB_100t" + suffix);
        }

        internal static void OnPieceDied(Minion piece)
        {
            if (piece.IsSilenced || piece[GameTag.STARSHIP_PIECE] == 0) return;
            Controller controller = piece.Controller;
            Minion ship = Construction(controller);
            if (ship == null)
            {
                if (controller.BoardZone.IsFull) return;
                ship = (Minion)Entity.FromCard(controller, ShipCard(controller.HeroClass));
                ship[GameTag.DORMANT] = 1;
                controller.BoardZone.Add(ship, Math.Min(piece.LastBoardPosition, controller.BoardZone.Count));
            }
            // Blizzard's native contract transfers base stats/effects, not buffs
            // or enchantments applied to the piece before its death.
            piece[ShipOf] = ship.Id;
            ship.AttackDamage += piece.Card.ATK;
            ship.BaseHealth += piece.Card.Health;
            ship.HasTaunt |= piece.Card.Taunt;
            ship.HasCharge |= piece.Card.Charge;
            ship.IsRush |= piece.Card.Rush;
            ship.HasWindfury |= piece.Card.Windfury;
            ship.HasDivineShield |= piece.Card.DivineShield;
            ship.HasStealth |= piece.Card.Stealth;
            ship.HasLifeSteal |= piece.Card.LifeSteal;
            ship.Poisonous |= piece.Card.Poisonous;
            ship.CantBeTargetedBySpells |= piece.Card.CantBeTargetedBySpells;
            ship[GameTag.REBORN] |= piece.Card[GameTag.REBORN];
            ship[GameTag.SPELLPOWER] += piece.Card.SpellPower;
            // SC_405e is the +1/+1 its battlecry gives; the launch enchantment is SC_405te.
            string enchantmentId = piece.Card.Id == "SC_405" ? "SC_405te" : piece.Card.Id + "e";
            Card enchantment = Cards.All.FirstOrDefault(card => card.Id == enchantmentId);
            if (enchantment?.Implemented == true)
                Enchantment.GetInstance(controller, piece, ship, enchantment);
        }

        /// <summary>Mana a launch costs now: 5 less the launch discount (SCV, Concussive Shells), never below 0.</summary>
        public static int LaunchCost(Controller controller) =>
            Math.Max(0, 5 - controller[GameTag.STARSHIP_LAUNCH_COST_DISCOUNT]);

        /// <summary>The next launch costs <paramref name="amount"/> less; discounts pile up until a launch spends them.</summary>
        public static void AddLaunchDiscount(Controller controller, int amount) =>
            controller[GameTag.STARSHIP_LAUNCH_COST_DISCOUNT] += amount;

        public static bool CanLaunch(Controller controller, Minion source) => controller != null && source != null &&
            source.Game == controller.Game && source.Controller == controller && source.Zone == controller.BoardZone &&
            source.Card[GameTag.STARSHIP] > 0 && source[GameTag.DORMANT] > 0 && source.BaseHealth > 0 &&
            controller.Game.CurrentPlayer == controller && controller.Game.State == State.RUNNING &&
            controller.Game.Step == Step.MAIN_ACTION && controller.Choice == null && controller.RemainingMana >= LaunchCost(controller);

        internal static void AddOptions(Controller controller, List<PlayerTask> options)
        {
            Minion ship = Construction(controller);
            if (CanLaunch(controller, ship)) options.Add(LaunchStarshipTask.Any(controller, ship));
        }

        public static bool Launch(Controller controller, Minion source)
        {
            if (!CanLaunch(controller, source)) return false;
            int cost = LaunchCost(controller);
            controller[GameTag.STARSHIP_LAUNCH_COST_DISCOUNT] = 0;
            int temporary = Math.Min(cost, controller.TemporaryMana);
            controller.TemporaryMana -= temporary;
            controller.UsedMana += cost - temporary;
            controller.TotalManaSpentThisGame += cost;
            Generic.NotifyManaSpent(controller, source, cost);
            controller.NumOptionsPlayedThisTurn++;
            LaunchShip(controller, source);
            return true;
        }

        /// <summary>
        /// (The Exodar): launch the Starship under construction without paying for it; the launch
        /// discount stays for a later launch. Returns the launched ship, or null when there is nothing to launch.
        /// </summary>
        public static Minion LaunchFree(Controller controller, Minion source)
        {
            if (controller == null || source == null || source.Controller != controller || source.Zone != controller.BoardZone ||
                source.Card[GameTag.STARSHIP] == 0 || source[GameTag.DORMANT] == 0 || source.BaseHealth <= 0)
                return null;
            return LaunchShip(controller, source);
        }

        internal static void Relaunch(Controller controller)
        {
            foreach (int id in controller.LaunchedStarshipIds.ToArray())
            {
                if (controller.BoardZone.IsFull || controller.Hero.ToBeDestroyed || controller.Opponent.Hero.ToBeDestroyed)
                    break;
                if (controller.Game.IdEntityDic.TryGetValue(id, out IPlayable blueprint) && blueprint is Minion source)
                    LaunchShip(controller, source, relaunch: true);
            }
        }

        private static Minion LaunchShip(Controller controller, Minion source, bool relaunch = false)
        {
            controller.LaunchedStarshipIds.Add(source.Id);
            controller[SuccessfulLaunches]++;
            foreach (IPlayable card in controller.HandZone.ToArray())
                CardSets.Standard.SoulFragmentCardsGen.UpdateDeployment(card);
            int position = relaunch ? -1 : source.ZonePosition;
            // Launch is a summon, never a spell cast or battlecry.
            Minion ship = (Minion)Generic.Copy(controller, source, source, Zone.PLAY, summon: false);
            ship.HasTaunt = source.HasTaunt;
            ship.HasCharge = source.HasCharge;
            ship.IsRush = source.IsRush;
            ship.HasWindfury = source.HasWindfury;
            ship.HasDivineShield = source.HasDivineShield;
            ship.HasStealth = source.HasStealth;
            ship.HasLifeSteal = source.HasLifeSteal;
            ship.Poisonous = source.Poisonous;
            ship.CantBeTargetedBySpells = source.CantBeTargetedBySpells;
            ship[GameTag.REBORN] = source[GameTag.REBORN];
            ship[GameTag.SPELLPOWER] = source[GameTag.SPELLPOWER];
            ship[GameTag.DORMANT] = 0;
            ship.Damage = 0;
            if (!relaunch)
                controller.SetasideZone.Add(controller.BoardZone.Remove(source));
            ActivateShipEnchantments(ship);
            Generic.SummonBlock(controller.Game, ship, position, source);
            // "When launched" effects: the PowerTask of the enchantments the pieces left on the ship.
            Enchantment[] onLaunch = ship.AppliedEnchantments?.Where(e => e.Power?.PowerTask != null).ToArray();
            if (onLaunch != null && onLaunch.Length > 0)
            {
                if (onLaunch.Length > 1)
                {
                    controller.Game.OnRandomHappened(true);
                    onLaunch = onLaunch.Shuffle(controller.Game.Random).ToArray();
                }
                controller.Game.TaskQueue.StartEvent();
                foreach (Enchantment e in onLaunch)
                    controller.Game.TaskQueue.Enqueue(e.Power.PowerTask, controller, ship, null);
                controller.Game.ProcessTasks();
                controller.Game.TaskQueue.EndEvent();
            }
            if (relaunch)
            {
                if (source[CopiedShipOf] > 0)
                    ship[CopiedShipOf] = source[CopiedShipOf];
            }
            else
            {
                source[CopiedShipOf] = ship.Id;
                foreach (IPlayable piece in controller.GraveyardZone.Where(p => p[ShipOf] == source.Id))
                    piece[ShipOf] = ship.Id;
            }
            controller.Game.DeathProcessingAndAuraUpdate();
            return ship;
        }

        internal static void SummonCopy(Minion ship)
        {
            Controller controller = ship.Controller;
            if (ship.Zone != controller.BoardZone || controller.BoardZone.IsFull)
                return;
            var copy = (Minion)Generic.Copy(controller, ship, ship, Zone.PLAY, summon: false, copyNativeTags: true);
            copy[CopiedShipOf] = ship[CopiedShipOf] > 0 ? ship[CopiedShipOf] : ship.Id;
            ActivateShipEnchantments(copy);
            Generic.SummonBlock(controller.Game, copy, -1, ship);
        }

        private static void ActivateShipEnchantments(Minion ship)
        {
            if (ship.AppliedEnchantments == null)
                return;
            foreach (Enchantment enchantment in ship.AppliedEnchantments)
            {
                enchantment.Power?.Trigger?.Activate(enchantment);
                enchantment.Power?.Aura?.Activate(enchantment);
            }
        }
    }
}
