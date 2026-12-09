// SPDX-License-Identifier: AGPL-3.0-or-later

using SabberStoneBasicAI.Policy;

namespace SabberStoneBasicAI.Score
{
	public static class VisibleStateScore
	{
		public const int WinScore = 100000;
		public const int LossScore = -100000;

		public static int Calculate(PolicyObservation obs)
		{
			if (obs == null)
				return 0;

			if (obs.IsGameOver)
			{
				if (obs.WinnerPlayerId.HasValue)
				{
					if (obs.WinnerPlayerId.Value == obs.PerspectivePlayerId)
						return WinScore;
					return LossScore;
				}
				return 0; // tie
			}

			int score = 0;

			// 1. Hero effective health difference
			int friendlyHeroHealth = (obs.FriendlyHero != null) ? (obs.FriendlyHero.Health + obs.FriendlyHero.Armor) : 0;
			int opponentHeroHealth = (obs.OpponentHero != null) ? (obs.OpponentHero.Health + obs.OpponentHero.Armor) : 0;
			score += (friendlyHeroHealth - opponentHeroHealth) * 2;

			// 2. Minion attack/health difference & taunt/divine shield values
			int friendlyMinionStats = 0;
			int friendlyTauntShield = 0;
			if (obs.FriendlyBoard != null)
			{
				foreach (var m in obs.FriendlyBoard)
				{
					friendlyMinionStats += m.Attack * 2 + m.Health;
					if (m.HasTaunt)
						friendlyTauntShield += 2 + m.Health;
					if (m.HasDivineShield)
						friendlyTauntShield += 3 + m.Attack;
				}
			}

			int opponentMinionStats = 0;
			int opponentTauntShield = 0;
			if (obs.OpponentBoard != null)
			{
				foreach (var m in obs.OpponentBoard)
				{
					opponentMinionStats += m.Attack * 2 + m.Health;
					if (m.HasTaunt)
						opponentTauntShield += 2 + m.Health;
					if (m.HasDivineShield)
						opponentTauntShield += 3 + m.Attack;
				}
			}

			score += (friendlyMinionStats - opponentMinionStats);
			score += (friendlyTauntShield - opponentTauntShield);

			// 3. Hand count difference (without identity of opponent's hand)
			int friendlyHandCount = obs.FriendlyHand?.Count ?? 0;
			score += (friendlyHandCount - obs.OpponentHandCount) * 4;

			return score;
		}
	}
}
