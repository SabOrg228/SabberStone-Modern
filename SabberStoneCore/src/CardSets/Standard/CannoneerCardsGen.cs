// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>the Cannoneer package of Escape from Violet Hold.</summary>
	internal static class CannoneerCardsGen
	{
		private const string Cannoneer = "CAP_107t";
		private static readonly string[] Ammo = { "JAIL_458t1", "JAIL_458t2", "JAIL_458t3", "JAIL_458t4" };

		private static void Fire(Game g, Controller c, IEntity source)
		{
			foreach (Minion m in M74.Row(c).Where(m => m.Card.Id == Cannoneer).ToList())
			{
				for (int shot = DeathwardenCardsGen.CannoneerShots(c); shot > 0; shot--)
				{
					ICharacter target = M74.RandomOf(g, M85.Enemies(c));
					if (target != null)
						M85.Hit(source, target, 1);
				}
			}
		}

		private static void ChooseAmmo(Game g, Controller c, IEntity source)
		{
			Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
				Ammo.Select(Cards.FromId).ToArray(),
				new CustomTask((g2, c2, s2, t2, st2) =>
				{
					if (!(t2 is IPlayable picked))
						return;
					new WeaponTask(picked.Card.Id).Process(g2, c2, s2, t2, st2);
				}));
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [CAP_105] Hook n' Heave - Discover a Pirate. Summon two 1/1 Cannoneers.
			cards["CAP_105"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					new SummonTask(Cannoneer, 2).Process(g, c, s, t, st);
					Card[] offers = M64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.IsRace(Race.PIRATE));
					if (offers.Length > 0)
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers, null);
				})
			});

			// [CAP_102] Land Ho! - Draw 2 cards. Summon two 1/1 Cannoneers.
			cards["CAP_102"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(new DrawTask(2), new SummonTask(Cannoneer, 2))
			});

			// [CAP_103] Hand Cannon - After your hero attacks, your Cannoneers FIRE!
			cards["CAP_103"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) => Fire(g, c, s))
				}
			});

			// [JAIL_503] Blackpaw's Whip - Costs (1) less for each Coin you're holding. Deathrattle: Draw a card.
			cards["JAIL_503"] = new CardDef(new Power
			{
				Aura = new Auras.AdaptiveCostEffect(p => p.Controller.HandZone.Count(h =>
					h.Card.Id == "GAME_005" || h.Card.Id.StartsWith("JAIL_COIN"))),
				DeathrattleTask = new DrawTask()
			});

			// [JAIL_376] Ball and Chain - Deathrattle: Give your damaged minions +1/+2.
			cards["JAIL_376"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M74.Row(c).Where(m => m.Damage > 0).ToList())
						M74.Enchant(g, s, m, "JAIL_376e");
				})
			});
			cards["JAIL_376e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) });

			// [JAIL_458] Tiny Pal - Battlecry: Choose your elemental ammunition! (After your hero attacks, choose another.)
			cards["JAIL_458"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => ChooseAmmo(g, c, s))
			});
			foreach (string id in Ammo)
				cards[id] = new CardDef(new Power
				{
					Trigger = new Trigger(TriggerType.AFTER_ATTACK)
					{
						TriggerSource = TriggerSource.HERO,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							switch (((IPlayable)s).Card.Id)
							{
								case "JAIL_458t1":
									for (int i = 0; i < 2; i++)
									{
										ICharacter enemy = M74.RandomOf(g, M85.Enemies(c)
											.Where(e => e != c.Hero).ToList());
										if (enemy != null)
											enemy[GameTag.FROZEN] = 1;
									}
									break;
								case "JAIL_458t2":
									foreach (ICharacter enemy in M85.Enemies(c).ToList())
										M85.Hit(s, enemy, 1);
									break;
								case "JAIL_458t3":
									Minion summoned = M85.Summon(g, c, s, M85.RandomMinionOfCost(g, 3));
									if (summoned != null)
										summoned[GameTag.TAUNT] = 1;
									break;
								case "JAIL_458t4":
									Card card = GoldwingMinionsCardsGen.RandomCard(g, p =>
										p.Type == CardType.MINION && p[GameTag.BATTLECRY] > 0);
									if (card != null)
									{
										GoldwingMinionsCardsGen.AddToHand(c, s, card);
										M85.ReduceCost(g, s, c.HandZone.LastOrDefault(), 2);
									}
									break;
							}
							ChooseAmmo(g, c, s);
						})
					}
				});
		}
	}
}
