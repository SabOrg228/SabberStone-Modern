using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Loader;

namespace SabberStoneCore.src.Loader
{
	public class CardDef
	{
		public Dictionary<PlayReq, int> PlayReqs { get; private set; }

		public string[] Entourage { get; private set; }

		public Power Power { get; private set; }

		/// <summary>Extra condition for an optional target (REQ_TARGET_IF_AVAILABLE) that no PlayReq expresses.</summary>
		public AvailabilityPredicate TargetingAvailability { get; set; }

		/// <summary>Extra filter for the valid targets of the card that no PlayReq expresses (e.g. a particular minion card).</summary>
		public TargetingPredicate TargetingPredicate { get; set; }

		public CardDef()
		{
		}
		public CardDef(Dictionary<PlayReq, int> playReq)
		{
			PlayReqs = playReq;
		}

		public CardDef(Power power)
		{
			Power = power;
		}

		public CardDef(string[] entourage, Power power)
		{
			Entourage = entourage;
			Power = power;
		}

		public CardDef(Dictionary<PlayReq, int> playReq, Power power)
		{
			Entourage = null;
			PlayReqs = playReq;
			Power = power;
		}

		public CardDef(string[] entourage, Dictionary<PlayReq, int> playReq, Power power)
		{
			Entourage = entourage;
			PlayReqs = playReq;
			Power = power;
		}
	}
}
