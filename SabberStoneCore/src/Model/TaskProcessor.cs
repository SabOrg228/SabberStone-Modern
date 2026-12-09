#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as
// published by the Free Software Foundation, either version 3 of the
// License.
// SabberStone is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU Affero General Public License for more details.
#endregion
//#define LOGEVENT
using System;
using System.Collections;
using System.Collections.Generic;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Exceptions;

//using TaskInstance = System.ValueTuple<SabberStoneCore.Tasks.ISimpleTask, SabberStoneCore.Model.Entities.Controller, SabberStoneCore.Model.Entities.IEntity, SabberStoneCore.Model.Entities.IEntity>;

namespace SabberStoneCore.Model
{
	public class TaskQueue
	{
		private class TaskInstance
		{
			public readonly ISimpleTask Task;
			public readonly Controller Controller;
			public readonly IEntity Source;
			public readonly IPlayable Target;

			public TaskInstance(in ISimpleTask task, in Controller controller, in IEntity source, in IPlayable target)
			{
				Task = task;
				Controller = controller;
				Source = source;
				Target = target;
			}

			public static implicit operator (ISimpleTask, Controller, IEntity, IPlayable) (TaskInstance t)
			{
				return (t.Task, t.Controller, t.Source, t.Target);
			}

			public void Deconstruct(out ISimpleTask simpleTask, out Controller controller, out IEntity entity, out IPlayable target)
			{
				simpleTask = Task;
				controller = Controller;
				entity = Source;
				target = Target;
			}
		}

		//private readonly struct Event
		//{
		//	public readonly Queue<TaskInstance> Queue;

		//	public Event(Queue<TaskInstance> newQueue)
		//	{
		//		Queue = newQueue;
		//	}
		//}

		private readonly Game _game;
		private readonly Stack<Queue<TaskInstance>> _eventStack;
		//private readonly Stack<Event> _eventStack;
		private readonly Queue<TaskInstance> _baseQueue;
		private readonly Queue<TaskInstance> _pendingTasks;
#if LOGEVENT
		private int _stackHeight;
#endif

		public TaskQueue(Game game)
		{
			_game = game;
			_eventStack = new Stack<Queue<TaskInstance>>();
			//_eventStack = new Stack<Event>();
			_baseQueue = new Queue<TaskInstance>();
			CurrentQueue = _baseQueue;
			_pendingTasks = new Queue<TaskInstance>();
		}

		//private Queue<TaskInstance> CurrentQueue => _eventStack.Count == 0 ? _baseQueue : _eventStack.Peek();
		private Queue<TaskInstance> CurrentQueue { get; set; }

		// nothing left in current event
		//public bool IsEmpty => _eventFlag || CurrentQueue.Count == 0;
		public bool IsEmpty => CurrentQueue == null || CurrentQueue.Count == 0;

		// Between public actions both are 0.
		internal int EventDepth => _eventStack.Count;
		internal int PendingTaskCount => _pendingTasks.Count;

		public ISimpleTask CurrentTask { get; private set; }
		internal IEntity CurrentSource { get; private set; }
		private int _shuffleControllers;
		private bool _processingTask;
		// All targets of one healing effect share its inversion. Nested tasks resolve independently.
		private IPlayable _invertedHealingSource;

		internal bool IsInvertedHealing(IPlayable source) => _invertedHealingSource == source;

		internal void MarkInvertedHealing(IPlayable source)
		{
			if (_processingTask)
				_invertedHealingSource = source;
		}

		// One resolved effect can insert a batch through several helper tasks.
		// Independently triggered effects have their own batch, including nested triggers.
		internal TaskState ProcessTask(ISimpleTask task, Controller controller, IEntity source,
			IPlayable target, TaskStack stack = null)
		{
			int previous = _shuffleControllers;
			bool processing = _processingTask;
			IPlayable previousHealingSource = _invertedHealingSource;
			_shuffleControllers = 0;
			_processingTask = true;
			_invertedHealingSource = null;
			try { return task.Process(_game, controller, source, target, stack); }
			finally
			{
				_shuffleControllers = previous;
				_processingTask = processing;
				_invertedHealingSource = previousHealingSource;
			}
		}

		internal bool FirstShuffleInTask(Controller controller)
		{
			int bit = 1 << controller.PlayerId;
			if (_processingTask && (_shuffleControllers & bit) != 0) return false;
			_shuffleControllers |= bit;
			return true;
		}

		public void StartEvent()
		{
			//_eventFlag = true;
			//_numEventsStarted++;
			//_eventStack.Push(null);

			_eventStack.Push(CurrentQueue);
			CurrentQueue = null;

#if LOGEVENT
			if (_game.Logging)
			{
				//var sb = new System.Text.StringBuilder("Event Starts");
				//for (int i = 0; i < 10 - _stackHeight; i++)
				//	sb.Append("----");
				_game.Log(LogLevel.DEBUG, BlockType.ACTION, "TaskQueue",
					//sb.ToString()
					$"Event ({_stackHeight}) Starts"
				);
				_stackHeight++;
			}
#endif
		}

		public void EndEvent()
		{
#if LOGEVENT
			if (_game.Logging)
			{
				//var sb = new System.Text.StringBuilder("Event Ends--");
				//for (int i = 0; i < 10 - _stackHeight; i++)
				//	sb.Append("----");
				//_stackHeight--;
				_stackHeight--;
				_game.Log(LogLevel.DEBUG, BlockType.ACTION, "TaskQueue",
					//sb.ToString()
					$"Event ({_stackHeight}) Ends"
				);
			}
#endif



			//if (!_eventFlag)
			//{
			//	if (_eventStack.Count > 0)
			//		_eventStack.Pop();
			//}
			//else
			//{
			//	_eventFlag = false;
			//	_numEventsStarted--;
			//}

			//if (_numEventsStarted > 0)
			//	_eventFlag = true;

			CurrentQueue = _eventStack.Pop();
		}

		public void Enqueue(in ISimpleTask task, in Controller controller, in IEntity source, in IPlayable target)
		{
			//if (_eventFlag)	// flag = true means Event starts and no tasks queue yet
			//{
			//	if (CurrentQueue.Count != 0) // Check if an ongoing event exists
			//		_eventStack.Push(new Queue<TaskInstance>());

			//	_eventFlag = false;
			//	_numEventsStarted--;
			//}

			//Stack<Queue<TaskInstance>> stack = _eventStack;
			Queue<TaskInstance> queue = CurrentQueue;
			if (queue == null)
			{
				queue = new Queue<TaskInstance>();
				CurrentQueue = queue;
			}

			queue.Enqueue(new TaskInstance(task, controller, source, target));

#if LOGEVENT
			_game.Log(LogLevel.DEBUG, BlockType.TRIGGER, "TaskQueue",
				!_game.Logging ? "" : $"{task.GetType().Name} is Enqueued in {_eventStack.Count}th stack");
#endif
		}

		public void EnqueueBase(in ISimpleTask task, in Controller controller, in IEntity source, in IPlayable target)
		{
			//_baseQueue.Enqueue((task, controller, source, target));
			//if (!_eventFlag && _eventStack.Count == 0)
			//{
			//	_eventStack.Push(new Queue<TaskInstance>(_baseQueue));
			//	_baseQueue.Clear();
			//}

			_baseQueue.Enqueue(new TaskInstance(in task, in controller, in source, in target));

			_game.Log(LogLevel.DEBUG, BlockType.TRIGGER, "TaskQueue",
				!_game.Logging ? "" : $"{task.GetType().Name} is Enqueued in 0th stack");
		}

		/// <summary>
		/// Queue a task that will be processed after a task is queued and processed.
		/// </summary>
		/// <param name="task"></param>
		public void EnqueuePendingTask(in ISimpleTask task, in Controller controller, in IEntity source, in IPlayable target)
		{
			_pendingTasks.Enqueue(new TaskInstance(in task, in controller, in source, in target));
			_hasPendingTask = true;
		}

		private bool _hasPendingTask;

		public void ResumePendingTasks()
		{
			if (!_hasPendingTask) return;
			_hasPendingTask = false;

			do CurrentQueue.Enqueue(_pendingTasks.Dequeue());
			while (_pendingTasks.Count != 0);
		}

		public TaskState Process()
		{
			// Dequeue before processing: a task can process the queue again (Game.GraveYard for Reborn),
			// and the running task must not be met there a second time.
			(ISimpleTask task, Controller controller, IEntity source, IPlayable target) = CurrentQueue.Dequeue();
			ISimpleTask temp = CurrentTask;
			CurrentTask = task;

			//if (currentTask is StateTaskList tasks)
			//	tasks.Stack = new TaskStack(_game);

			_game.Log(LogLevel.VERBOSE, BlockType.TRIGGER, "TaskQueue", !_game.Logging ? "" : $"LazyTask[{source}]: '{CurrentTask.GetType().Name}' is processed!" +
			                                                                                $"'{source.Card.Text?.Replace("\n", " ")}'");
			if (_game.History)
				_game.PowerHistory.Add(PowerHistoryBuilder.BlockStart(task.IsTrigger ? BlockType.TRIGGER : BlockType.POWER, source.Id, "", -1, target?.Id ?? 0));

			TaskState success;
#if DEBUG
			try
			{
#endif
				IEntity previousSource = CurrentSource;
				CurrentSource = source;
				try { success = ProcessTask(task, controller, source, target); }
				finally { CurrentSource = previousSource; }
#if DEBUG
			}
			catch (Exception e)
			{
				throw new TaskException(
					$"Exception occurs during processing a task.\nTask:{task}, Source:{source}, Target:{target}", e);
			}
#endif

			if (_game.History)
				_game.PowerHistory.Add(PowerHistoryBuilder.BlockEnd());

			// reset between task execution
			//_game.TaskStack.Reset();

			CurrentTask = temp;

			return success;
		}

		public void Execute(in ISimpleTask task, in Controller controller, in IPlayable source, in IPlayable target, int number = 0)
		{

			_game.Log(LogLevel.VERBOSE, BlockType.TRIGGER, "TaskQueue", !_game.Logging ? "" : $"PriorityTask[{source}]: '{task.GetType().Name}' is processed!" +
			                                                                                $"'{source.Card.Text?.Replace("\n", " ")}'");

			// power block
			if (controller.Game.History)
				controller.Game.PowerHistory.Add(PowerHistoryBuilder.BlockStart(BlockType.POWER, source.Id, "", -1, target?.Id ?? 0));

			IEntity previousSource = CurrentSource;
			CurrentSource = source;
			try { ProcessTask(task, controller, source, target); }
			finally { CurrentSource = previousSource; }

			if (controller.Game.History)
				controller.Game.PowerHistory.Add(PowerHistoryBuilder.BlockEnd());

			//_game.TaskStack.Reset();
		}

		public void ClearCurrentEvent()
		{
			CurrentQueue.Clear();
		}

		internal ISimpleTask DetachCurrentEvent()
		{
			var captured = new List<(ISimpleTask Task, int Controller, int Source, bool ControllerSource, int Target)>();
			if (CurrentQueue != null)
				while (CurrentQueue.Count > 0)
				{
					TaskInstance item = CurrentQueue.Dequeue();
					captured.Add((item.Task, item.Controller.Id, item.Source.Id, item.Source is Controller, item.Target?.Id ?? 0));
				}
			return new CustomTask((game, controller, source, target, stack) =>
			{
				foreach (var item in captured)
					game.TaskQueue.Enqueue(item.Task, game.ControllerById(item.Controller),
						item.ControllerSource ? (IEntity)game.ControllerById(item.Source) : game.IdEntityDic[item.Source],
						item.Target == 0 ? null : game.IdEntityDic[item.Target]);
			});
		}

		public void Clone()
		{
			//return new TaskQueue();
		}
	}


	internal class EventMetaData
	{
		public IPlayable EventSource { get; set; }
		public IPlayable EventTarget { get; set; }
		public int EventNumber { get; set; }
		internal bool DeferLifesteal { get; }

		public EventMetaData(IPlayable source, IPlayable target, int number = 0, bool deferLifesteal = false)
		{
			EventSource = source;
			EventTarget = target;
			EventNumber = number;
			DeferLifesteal = deferLifesteal;
		}
	}
}
