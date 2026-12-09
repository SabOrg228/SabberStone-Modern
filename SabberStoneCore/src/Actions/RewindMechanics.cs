// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Rewind (TIME_TRAVEL). The server keeps a snapshot of the game taken before a Rewind card is played; after
    /// the card resolves the player picks Keep (TIME_000ta) or Rewind (TIME_000tb). Rewind restores the whole game
    /// to the snapshot, the random state rolls anew and the card is played again — without a second choice, entity
    /// ids continuing from the snapshot (replay, ).
    /// </summary>
    public static class RewindMechanics
    {
        public const string KeepId = "TIME_000ta";
        public const string RewindId = "TIME_000tb";
        // Morchie's aura (END_036e on the player) holds while Morchie is on the board and not silenced.
        public const string Morchie = "END_036";

        // Cards played again as another card after a Rewind: fewer Rewinds left, or the post-Rewind text.
        private static readonly Dictionary<string, string> Rewound = new Dictionary<string, string>
        {
            ["TIME_038"] = "TIME_038t1",
            ["TIME_038t1"] = "TIME_038t2",
            ["TIME_038t2"] = "TIME_038t3",
            ["TIME_EVENT_999"] = "TIME_EVENT_999t",
        };

        internal sealed class Pending
        {
            public Game Snapshot;
            public int ControllerId, SourceId, TargetId, ZonePosition, ChooseOne;
            public bool Offered, Requested;

            public Pending Copy() => (Pending)MemberwiseClone();
        }

        private static readonly ISimpleTask Pick = new CustomTask((g, c, source, picked, stack) =>
        {
            if (g.Rewind == null) return;
            if (picked.Card.Id == RewindId) g.Rewind.Requested = true;
            else g.Rewind = null;
        });

        /// <summary>The snapshot to keep when <paramref name="task"/> plays a Rewind card from hand, else null.</summary>
        internal static Game BeforePlay(Game game, PlayerTask task)
        {
            if (game.Rewind != null || !(task is PlayCardTask) || !task.HasSource) return null;
            IPlayable source = task.Source;
            // TIME_038t1/t2 carry USED_REWIND=1 in the card data and still Rewind: a chain card is its own counter.
            if (source.Zone?.Type != Zone.HAND || source.Card[GameTag.REWIND] == 0 ||
                source[GameTag.USED_REWIND] > 0 && !Rewound.ContainsKey(source.Card.Id))
                return null;
            Game snapshot = game.Clone(resetRandomSeed: false);
            snapshot.Rewind = null;
            return snapshot;
        }

        /// <summary>Called at the end of every <see cref="Game.Process"/>: offers the choice, or rewinds.</summary>
        internal static void AfterProcess(Game game, PlayerTask task, Game snapshot, bool result)
        {
            if (snapshot != null && result && task.Source.Zone?.Type != Zone.HAND)
                game.Rewind = new Pending
                {
                    Snapshot = snapshot,
                    ControllerId = task.Controller.Id,
                    SourceId = task.Source.Id,
                    TargetId = task.HasTarget ? task.Target.Id : 0,
                    ZonePosition = ((PlayCardTask)task).ZonePosition,
                    ChooseOne = task.ChooseOne,
                };

            Pending pending = game.Rewind;
            if (pending == null) return;
            if (game.State == State.COMPLETE || game[GameTag.NEXT_STEP] == (int)Step.FINAL_WRAPUP)
            {
                game.Rewind = null;
                return;
            }

            if (pending.Requested)
            {
                Replay(game, pending);
                return;
            }

            Controller controller = game.ControllerById(pending.ControllerId);
            if (pending.Offered || controller.Choice != null || !game.TaskQueue.IsEmpty)
                return;

            IPlayable source = game.IdEntityDic[pending.SourceId];
            if (controller.BoardZone.Any(m => m.Card.Id == Morchie && !m.IsSilenced))
            {
                // Morchie: both outcomes are kept — the effect resolves once more on top, no choice (assumption,
                // no replay shows it).
                game.Rewind = null;
                ICharacter target = pending.TargetId > 0 ? game.IdEntityDic[pending.TargetId] as ICharacter : null;
                game.TaskQueue.StartEvent();
                source.ActivateTask(PowerActivation.POWER, target, pending.ChooseOne);
                game.ProcessTasks();
                game.TaskQueue.EndEvent();
                game.DeathProcessingAndAuraUpdate();
                return;
            }

            pending.Offered = true;
            Generic.CreateChoiceCards(controller, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
                new[] { Cards.FromId(KeepId), Cards.FromId(RewindId) }, Pick);
        }

        private static void Replay(Game game, Pending pending)
        {
            long seed = game.Random.NextLong();
            game.RestoreFrom(pending.Snapshot);
            game.SetRandomSeed(seed);
            game.OnRandomHappened(true);

            Controller controller = game.ControllerById(pending.ControllerId);
            IPlayable source = game.IdEntityDic[pending.SourceId];
            if (Rewound.TryGetValue(source.Card.Id, out string next))
                source = Generic.ChangeEntityBlock(controller, source, Cards.FromId(next), false);
            else
                source[GameTag.USED_REWIND] = 1;

            ICharacter target = pending.TargetId > 0 ? game.IdEntityDic[pending.TargetId] as ICharacter : null;
            game.Process(new PlayCardTask(controller, source, target, pending.ZonePosition, pending.ChooseOne));
        }
    }
}
