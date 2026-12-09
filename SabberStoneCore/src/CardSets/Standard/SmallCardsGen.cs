// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// small subsystems. Choose Thrice (VAC_907, WORK_025), Forgetful (WW_418),
	/// a Deathrattle gift (RLK_867), Summoned When Drawn (EDR_260) and a Repeatable Quest (TLC_426).
	/// </summary>
	internal static class SmallCardsGen
	{
		/// <summary>
		/// Choose Thrice: the same options are offered three times in a row (replays), each pick is cast
		/// for free, a pick may repeat. The choices queue up behind each other.
		/// </summary>
		private static ISimpleTask ChooseThrice(params string[] options) => new CustomTask((g, c, s, t, st) =>
		{
			Card[] offers = options.Select(Cards.FromId).ToArray();
			for (int i = 0; i < 3; i++)
				Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.CAST, offers, null);
		});

		/// <summary>An option of a Choose Thrice minion: a buff for the minion that offered it (the CREATOR of the option).</summary>
		private static CardDef BuffCreator(string enchantment) => new CardDef(new Power
		{
			PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				if (g.IdEntityDic.TryGetValue(s[GameTag.CREATOR], out IPlayable minion) && minion.Zone is BoardZone)
					Generic.AddEnchantmentBlock(g, Cards.FromId(enchantment), (IPlayable)s, minion);
			})
		});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [VAC_907] Sleep Under the Stars - Choose Thrice - Draw 2 cards; Gain 5 Armor; Refresh 3 Mana Crystals.
			cards["VAC_907"] = new CardDef(new Power
			{
				PowerTask = ChooseThrice("VAC_907t1", "VAC_907t2", "VAC_907t3")
			});
			cards["VAC_907t1"] = new CardDef(new Power { PowerTask = new DrawTask(2) });
			cards["VAC_907t2"] = new CardDef(new Power { PowerTask = new ArmorTask(5) });
			cards["VAC_907t3"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => c.UsedMana = System.Math.Max(0, c.UsedMana - 3))
			});

			// [WORK_025] Number Cruncher - Rush, Taunt. Choose Thrice - Gain +2 Attack; or +2 Health.
			cards["WORK_025"] = new CardDef(new Power { PowerTask = ChooseThrice("WORK_025a", "WORK_025b") });
			cards["WORK_025a"] = BuffCreator("WORK_025ae");
			cards["WORK_025b"] = BuffCreator("WORK_025be");
			cards["WORK_025ae"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) });
			cards["WORK_025be"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(2)) });

			// [WW_418] Ogre-Gang Outlaw - Rush. 50% chance to attack the wrong enemy (Forgetful, Attack.cs).
			cards["WW_418"] = new CardDef();

			// [RLK_867] Vrykul Necrolyte - Battlecry: Give a friendly minion "Deathrattle: Summon a 2/2 Zombie with Rush."
			cards["RLK_867"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new AddEnchantmentTask("RLK_867e", EntityType.TARGET)
			});
			cards["RLK_867e"] = new CardDef(new Power { DeathrattleTask = new SummonTask("RLK_018t") });
			// [RLK_018t] Rampaging Zombie - 2/2 Rush (Plague Strike keeps its own local copy of the token).
			cards["RLK_018t"] = new CardDef();

			// [EDR_260] Illusory Greenwing - Taunt. Deathrattle: Shuffle two 4/5 Dragons with Taunt into your deck.
			// They're Summoned When Drawn.
			cards["EDR_260"] = new CardDef(new Power { DeathrattleTask = new AddCardTo("EDR_260t", EntityType.DECK, 2) });

			// [EDR_260t] Illusion - Summoned When Drawn. Taunt. The drawn card leaves the hand and enters the
			// board at once (replays show no draw of it: the order hand -> board is assumed). With no room on
			// the board it stays in the hand.
			cards["EDR_260t"] = new CardDef(new Power
			{
				TopdeckTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion illusion) || illusion.Zone != c.HandZone || c.BoardZone.IsFull)
						return;
					c.HandZone.Remove(illusion);
					Generic.SummonBlock.Invoke(g, illusion, -1, illusion);
				})
			});

			// [TLC_426] Dive the Golakka Depths - Repeatable Quest: Summon 6 Murlocs. Reward: Murlocs you summon gain +1/+1.
			// Replays: each Murloc summoned first gets +X/+X (X = TAG_SCRIPT_DATA_NUM_1 of the quest, 0 at the start),
			// then counts for the quest; the sixth resets the progress and raises X by one, and the quest stays
			// in play. So the sixth Murloc of a round still gets the old bonus.
			cards["TLC_426"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsRace(Race.MURLOC),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Spell quest) || quest.Zone != c.SecretZone || !(t is Minion murloc))
							return;
						int bonus = quest[GameTag.TAG_SCRIPT_DATA_NUM_1];
						if (bonus > 0)
							Generic.AddEnchantmentBlock(g, Cards.FromId("TLC_426e2"), quest, murloc, bonus, bonus);
						quest.QuestProgress++;
						if (quest.QuestProgress < quest.QuestTotalProgress)
							return;
						quest.QuestProgress = 0;
						quest[GameTag.TAG_SCRIPT_DATA_NUM_1] = bonus + 1;
					})
				}
			});
			cards["TLC_426e"] = new CardDef();
			cards["TLC_426e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true }
			});
			// [TLC_426t] The Sacred Cave - the reward of the non-repeatable form; unused by the Repeatable Quest.
			cards["TLC_426t"] = new CardDef();
		}
	}
}
