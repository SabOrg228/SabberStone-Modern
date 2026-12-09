// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Search;
using SabberStoneSilverfish.Adapter;
using SabberStoneSilverfish.Compatibility;
using SabberStoneSilverfish.Reference;

namespace SabberStoneSilverfish.Oracle
{
	public sealed class SilverfishPenaltyOracle : ICandidateEvaluator
	{
		private readonly object _syncLock = new object();
		private readonly PenaltyManager _penaltyManager;

		public SilverfishPenaltyOracle(PenaltyManager penaltyManager = null)
		{
			_penaltyManager = penaltyManager ?? new PenaltyManager();
		}

		public PenaltyResult EvaluateAction(SilverfishBoardView beforeBoard, SilverfishActionView action, SilverfishBoardView afterBoard)
		{
			if (beforeBoard == null || action == null)
			{
				return PenaltyResult.GenericFallback("generic_fallback", "null_context");
			}

			lock (_syncLock)
			{
				try
				{
					// Unknown or unmapped card check
					if (action.SourceCardResolution != null &&
						(action.SourceCardResolution.Status == CardMappingStatus.Unmapped || !action.SourceCardResolution.IsSupported))
					{
						return new PenaltyResult
						{
							Value = 0,
							ReasonCodes = new[] { "unmapped_card", "generic_fallback" },
							UsedGenericFallback = true,
							Error = null
						};
					}

					return _penaltyManager.Evaluate(beforeBoard, action, afterBoard);
				}
				catch (Exception ex)
				{
					return PenaltyResult.GenericFallback("silverfish_oracle_error", ex.GetType().Name + ": " + ex.Message);
				}
			}
		}

		public CandidateAdjustment Evaluate(PolicyObservation before, ActionKey action, PolicyObservation after, SearchPathContext path)
		{
			if (before == null || action == null)
			{
				return new CandidateAdjustment
				{
					Value = 0,
					ReasonCodes = new[] { "generic_fallback" },
					Error = "null_context"
				};
			}

			lock (_syncLock)
			{
				try
				{
					var beforeBoard = SilverfishStateAdapter.Adapt(before);
					var actionView = SilverfishActionAdapter.Adapt(action, before);
					var afterBoard = after != null ? SilverfishStateAdapter.Adapt(after) : beforeBoard;

					var penaltyResult = EvaluateAction(beforeBoard, actionView, afterBoard);

					return new CandidateAdjustment
					{
						Value = penaltyResult.Value,
						ReasonCodes = penaltyResult.ReasonCodes,
						Error = penaltyResult.Error
					};
				}
				catch (Exception ex)
				{
					return new CandidateAdjustment
					{
						Value = 0,
						ReasonCodes = new[] { "generic_fallback", "silverfish_oracle_error" },
						Error = ex.GetType().Name + ": " + ex.Message
					};
				}
			}
		}
	}
}
