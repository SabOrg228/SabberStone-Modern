// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneCore.Model;

namespace SabberStoneBasicAI.Policy
{
	public interface IActionPolicy
	{
		string PolicyId { get; }
		PolicyDecision Decide(Game game);
	}
}
