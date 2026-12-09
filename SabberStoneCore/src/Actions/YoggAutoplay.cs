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
    /// <summary>
    /// Explicit local approximation for Mastermind Yogg-Saron's extra turn.
    /// It is intentionally a bounded policy, not a claim about Blizzard's AI.
    /// </summary>
    public static class YoggAutoplay
    {
        public const int MaxActions = 64;
        public static readonly string[] OldGodIds = { "BE_009", "BE_013", "BE_017", "BE_784" };

        internal static void Arm(Controller controller)
        {
            if (controller == null || controller[OldGodMechanics.YoggBattlecryUsed] > 0)
                return;

            controller[OldGodMechanics.YoggBattlecryUsed] = 1;
            controller[OldGodMechanics.YoggAutoplayPending] = 1;
            controller.NumTurnsLeft++;
        }

        /// <summary>
        /// Called by Game.Process after the requested action and its task queue
        /// have completed. Nested policy actions see no pending flag and cannot
        /// recursively start another Yogg turn.
        /// </summary>
        internal static void AfterProcess(Game game, PlayerTask gameTask, bool result)
        {
            if (game == null || game.State != State.RUNNING || gameTask == null)
                return;

            Controller owner = game.Player1[OldGodMechanics.YoggAutoplayPending] > 0
                ? game.Player1
                : game.Player2[OldGodMechanics.YoggAutoplayPending] > 0 ? game.Player2 : null;
            if (owner == null || owner[OldGodMechanics.YoggAutoplayRunning] > 0 || game.CurrentPlayer != owner)
                return;

            owner[OldGodMechanics.YoggAutoplayPending] = 0;
            owner[OldGodMechanics.YoggAutoplayRunning] = 1;
            try
            {
                // NumTurnsLeft was incremented by the battlecry. End the normal
                // turn through the same public Options()->Process() path used
                // by a real player.
                if (!ResolveChoices(game, owner, MaxActions) || !ProcessEndTurn(game, owner))
                    return;
                Run(game, owner, MaxActions);
            }
            finally
            {
                game.ControllerById(owner.Id)[OldGodMechanics.YoggAutoplayRunning] = 0;
            }
        }

        /// <summary>Run the policy only while the owner controls the extra turn.</summary>
        internal static void Run(Game game, Controller owner, int maxActions)
        {
            int turn = game.Turn;
            int actionLimit = Math.Max(1, maxActions);
            for (int actions = 0; actions < actionLimit; actions++)
            {
                owner = game.ControllerById(owner.Id);
                if (game.State != State.RUNNING || game.CurrentPlayer != owner || game.Turn != turn ||
                    game.Step != Step.MAIN_ACTION && owner.Choice == null)
                    return;

                List<PlayerTask> options = owner.Options();
                if (options.Count == 0)
                    return;

                PlayerTask selected = Select(game, owner, options);
                if (selected == null)
                    return;

                if (!game.Process(selected))
                    return;
            }

            // A choice opened by the final bounded action still has to be
            // resolved legally before the policy can end its turn. Never call
            // a PlayerTask directly here: all transitions go through the
            // public Options()->Game.Process() path.
            owner = game.ControllerById(owner.Id);
            if (game.State == State.RUNNING && game.CurrentPlayer == owner && game.Turn == turn &&
                game.Step == Step.MAIN_ACTION && ResolveChoices(game, owner, actionLimit))
                ProcessEndTurn(game, owner);
        }

        private static bool ResolveChoices(Game game, Controller owner, int limit)
        {
            for (int choices = 0; choices < limit; choices++)
            {
                owner = game.ControllerById(owner.Id);
                if (owner.Choice == null) return true;
                List<PlayerTask> options = owner.Options();
                if (options.Count == 0)
                    return false;
                PlayerTask selected = Select(game, owner, options);
                if (selected == null || !game.Process(selected))
                    return false;
            }

            return game.ControllerById(owner.Id).Choice == null;
        }

        private static bool ProcessEndTurn(Game game, Controller owner)
        {
            if (game.State != State.RUNNING || game.CurrentPlayer != owner ||
                game.Step != Step.MAIN_ACTION)
                return false;

            PlayerTask endTurn = owner.Options()
                .FirstOrDefault(option => option.PlayerTaskType == PlayerTaskType.END_TURN);
            return endTurn != null && game.Process(endTurn);
        }

        private static PlayerTask Select(Game game, Controller owner, List<PlayerTask> options)
        {
            if (owner.Choice != null)
                return RandomTie(game, options);

            int bestScore = int.MinValue;
            var best = new List<PlayerTask>();
            foreach (PlayerTask option in options)
            {
                int score = Score(option);
                if (score > bestScore)
                {
                    bestScore = score;
                    best.Clear();
                    best.Add(option);
                }
                else if (score == bestScore)
                    best.Add(option);
            }

            return RandomTie(game, best);
        }

        private static int Score(PlayerTask option)
        {
            switch (option.PlayerTaskType)
            {
                case PlayerTaskType.OLD_GOD_ABILITY:
                    return 10000;
                case PlayerTaskType.MINION_ATTACK:
                case PlayerTaskType.HERO_ATTACK:
                    return 3000;
                case PlayerTaskType.HERO_POWER:
                    return 2000;
                case PlayerTaskType.PLAY_CARD:
                    return 1000 + (option.Source?.Cost ?? 0);
                case PlayerTaskType.CHOOSE:
                    return 9000;
                case PlayerTaskType.END_TURN:
                    return -100000;
                default:
                    return 100;
            }
        }

        private static PlayerTask RandomTie(Game game, IList<PlayerTask> options)
        {
            if (options == null || options.Count == 0)
                return null;
            if (options.Count == 1)
                return options[0];
            game.OnRandomHappened(true);
            return options[game.Random.Next(options.Count)];
        }

        internal static void DrawDrestagath(Game game, Controller controller)
        {
            IPlayable[] inDeck = controller.DeckZone
                .Where(card => card.Card[GameTag.OLD_GOD] > 0)
                .ToArray();
            if (inDeck.Length > 0)
            {
                if (inDeck.Length > 1) game.OnRandomHappened(true);
                Generic.Draw(controller, inDeck[game.Random.Next(inDeck.Length)]);
                return;
            }

            Card[] pool = OldGodIds.Select(Cards.FromId).Where(card => card != null).ToArray();
            if (pool.Length == 0)
                return;
            game.OnRandomHappened(pool.Length > 1);
            Generic.DrawCard(controller, pool[game.Random.Next(pool.Length)]);
        }
    }
}
