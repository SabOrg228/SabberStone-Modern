// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneBasicAI.Policy;
using SabberStoneBasicAI.Search;
using SabberStoneSilverfish.Compatibility;

namespace SabberStoneSilverfish.Adapter
{
	public static class SilverfishActionAdapter
	{
		public static SilverfishActionView Adapt(ActionKey actionKey, PolicyObservation currentObservation)
		{
			return SilverfishStateAdapter.AdaptAction(actionKey, currentObservation);
		}
	}
}
