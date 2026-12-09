// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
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
using Bonus = SabberStoneCore.CardSets.Standard.BonusMechanics;
using L = SabberStoneCore.CardSets.Standard.LocationMechanics;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;
using M86 = SabberStoneCore.CardSets.Standard.CataclysmMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>deathrattle minions, Lo'Gosh's Blood Fighters, Resuscitate and Runi's locations.</summary>
	internal static class DeathrattleCardsGen
	{
		private static readonly string[] BloodFighters = { "TIME_850", "TIME_850t", "TIME_850t1" };
		private static readonly string[] FelBeasts = { "TLC_446t2", "TLC_446t3", "TLC_446t4" };

		private static Minion Summon(Game g, Controller c, IEntity source, string id) =>
			M85.Summon(g, c, source, Cards.FromId(id));

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [TIME_603] Ticking Timebomb - Deathrattle: Destroy a random enemy minion.
			cards["TIME_603"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					M74.RandomOf(g, M85.EnemyMinions(c))?.Destroy())
			});

			// [EDR_978] Meadowstrider - Taunt. Deathrattle: Put a Meadowstrider on the bottom of your deck. It costs (1).
			cards["EDR_978"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.DeckZone.IsFull) return;
					IPlayable copy = Entity.FromCard(c, Cards.FromId("EDR_978"), null, c.DeckZone, -1, 0, s);
					M74.Enchant(g, s, copy, "TOY_806e");
				})
			});

			// [FIR_919] Everburning Phoenix - Costs (1) less for each card you've played this turn.
			// Deathrattle: At end of turn, get another Phoenix.
			cards["FIR_919"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.NumCardsPlayedThisTurn),
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					Generic.AddEnchantmentBlock(g, Cards.FromId("FIR_919e"), (IPlayable)s, c))
			});
			cards["FIR_919e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = true,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						M63.AddToHand(c, s, Cards.FromId("FIR_919"));
						((Enchantment)s).Remove();
					})
				}
			});

			// [TLC_401] Bonechill Stegodon - Deathrattle: Deal 6 damage to three random enemies.
			cards["TLC_401"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (ICharacter enemy in M86.Shuffled(g, M85.Enemies(c)).Take(3))
						M86.Hit(s, enemy, 6);
				})
			});

			// [DMF_734] Greybough - Taunt. Deathrattle: Give a random friendly minion "Deathrattle: Summon Greybough."
			cards["DMF_734"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion pick = M74.RandomOf(g, M74.Row(c).Where(m => m != s && M85.Alive(m)).ToList());
					if (pick != null) M74.Enchant(g, s, pick, "DMF_734e");
				})
			});
			cards["DMF_734e"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) => Summon(g, c, s, "DMF_734"))
			});

			// [TLC_240] Tyrannogill - Rush. Deathrattle: Summon three 2/1 Murlocs. Give them each a random Bonus Effect.
			cards["TLC_240"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (string id in new[] { "TLC_240t", "TLC_240t2", "TLC_240t3" })
					{
						Minion m = Summon(g, c, s, id);
						if (m != null) Bonus.GiveRandom(g, m);
					}
				})
			});

			// [EDR_465] Ysondre - Taunt. Deathrattle: Summon a random Dragon for each time Ysondre has died this game.
			cards["EDR_465"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					// the deathrattle runs after the dying Ysondre joined the graveyard
					int deaths = Math.Max(1, c.GraveyardZone.Count(p => p.Card.Id == "EDR_465"));
					for (int i = 0; i < deaths; i++)
						M85.Summon(g, c, s, M86.RandomMinion(g, p => p.IsRace(Race.DRAGON)));
				})
			});

			// [DEEP_036] Therazane - Taunt. Deathrattle: Double the stats of all Elementals in your hand and deck.
			cards["DEEP_036"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable p in c.HandZone.Concat(c.DeckZone).ToList())
						if (p is Minion m && m.Card.IsRace(Race.ELEMENTAL))
							Generic.AddEnchantmentBlock(g, Cards.FromId("DEEP_036e"), (IPlayable)s, m, m.AttackDamage, m.Health);
				})
			});
			cards["DEEP_036e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true }
			});

			// [DINO_422] Ankylodon - Taunt. Deathrattle: Summon two random 3-Cost Beasts. They attack random enemies.
			cards["DINO_422"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					var beasts = new List<Minion>();
					for (int i = 0; i < 2; i++)
					{
						Minion m = M85.Summon(g, c, s, M86.RandomMinion(g, p => p.Cost == 3 && p.IsRace(Race.BEAST)));
						if (m != null) beasts.Add(m);
					}
					foreach (Minion m in beasts)
						M86.AttackRandomEnemy(g, c, m);
				})
			});

			// [TLC_479] Deathrot Maw - Taunt. Deathrattle: Summon a random Fel Beast.
			cards["TLC_479"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) => Summon(g, c, s, M74.RandomOf(g, FelBeasts)))
			});
			foreach (string beast in FelBeasts)
				cards[beast] = new CardDef();
			cards["TLC_446t1"] = new CardDef();

			// [REV_015] Masked Reveler - Rush. Deathrattle: Summon a 2/2 copy of another minion in your deck.
			cards["REV_015"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable pick = M74.RandomOf(g, c.DeckZone.Where(p => p.Card.Type == CardType.MINION).ToList());
					if (pick == null) return;
					Minion m = M85.Summon(g, c, s, pick.Card);
					if (m != null) M74.Enchant(g, s, m, "REV_015t");
				})
			});
			cards["REV_015t"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(2)) });

			// [TIME_103] Chromie - Deathrattle: Draw another copy of cards you've played this game.
			cards["TIME_103"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (string id in c.PlayHistory.Where(e => e.SourceCard.Type != CardType.HERO_POWER)
						.Select(e => e.SourceCard.Id).Distinct().ToList())
					{
						IPlayable copy = c.DeckZone.FirstOrDefault(p => p.Card.Id == id);
						if (copy != null) Generic.Draw(c, copy);
					}
				})
			});

			// [DINO_431] Atlasaurus - Taunt. Deathrattle: Summon a random Taunt minion that costs (5) or more.
			cards["DINO_431"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					M85.Summon(g, c, s, M86.RandomMinion(g, p => p.Cost >= 5 && p[GameTag.TAUNT] == 1)))
			});

			// [EDR_891] Ravenous Felhunter - Deathrattle: Resurrect a friendly Deathrattle minion that costs (4) or less.
			// Replays show one new minion plus a SETASIDE display copy.
			cards["EDR_891"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable pick = M74.RandomOf(g, c.GraveyardZone.Where(p => p is Minion && !(p is Location) &&
						p.Card.Deathrattle && p.Card.Cost <= 4).ToList());
					if (pick != null) M85.Summon(g, c, s, pick.Card);
				})
			});

			// [EDR_892] Ferocious Felbat - Deathrattle: Resurrect a different friendly Deathrattle minion that costs (5) or more.
			cards["EDR_892"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable pick = M74.RandomOf(g, c.GraveyardZone.Where(p => p is Minion && !(p is Location) &&
						p.Card.Deathrattle && p.Card.Cost >= 5 && p.Card.Id != "EDR_892").ToList());
					if (pick != null) M85.Summon(g, c, s, pick.Card);
				})
			});

			// [ETC_071] Rin, Orchestrator of Doom - Taunt. Deathrattle: Both players draw 2 cards, discard 2 cards,
			// and destroy the top 2 cards of their deck.
			cards["ETC_071"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Controller p in new[] { c, c.Opponent })
					{
						for (int i = 0; i < 2; i++)
							Generic.Draw(p);
						for (int i = 0; i < 2; i++)
						{
							IPlayable card = M74.RandomOf(g, p.HandZone.ToList());
							if (card != null) Generic.DiscardBlock.Invoke(p, card);
						}
						for (int i = 0; i < 2 && !p.DeckZone.IsEmpty; i++)
						{
							IPlayable top = p.DeckZone.TopCard;
							if (top != null) Generic.RemoveFromZone.Invoke(p, top);
							if (top != null) CeaselessCardsGen.RecordDestroyedCard(g, top);
						}
					}
				})
			});

			// [EDR_861] Tranquil Treant - Deathrattle: Both players gain an empty Mana Crystal.
			cards["EDR_861"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					Generic.ChangeManaCrystal.Invoke(c, 1, false);
					Generic.ChangeManaCrystal.Invoke(c.Opponent, 1, false);
				})
			});

			// [TIME_850] Lo'Gosh, Blood Fighter - Fabled, Rush. Deathrattle: Summon a Blood Fighter from your hand.
			// It gains +5/+5 and attacks a random enemy. Broll gets Taunt and Valeera Elusive instead of the attack.
			cards["TIME_850"] = BloodFighter(attacks: true, extra: null);
			cards["TIME_850t"] = BloodFighter(attacks: false, extra: Effects.TauntEff);
			cards["TIME_850t1"] = BloodFighter(attacks: false, extra: Effects.CantBeTargetedBySpellsAndHeroPowers);
			cards["TIME_850e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(5)) });

			// [TLC_818] Resuscitate - Resurrect a 1, 2, and 3-Cost minion. Give them Reborn.
			cards["TLC_818"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int cost = 1; cost <= 3; cost++)
					{
						int wanted = cost;
						IPlayable pick = M74.RandomOf(g, c.GraveyardZone.Where(p => p is Minion && !(p is Location) &&
							p.Card.Cost == wanted).ToList());
						if (pick == null) continue;
						Minion m = M85.Summon(g, c, s, pick.Card);
						if (m != null) m[GameTag.REBORN] = 1;
					}
				})
			});

			Locations(cards);
		}

		private static CardDef BloodFighter(bool attacks, IEffect extra) => new CardDef(new Power
		{
			DeathrattleTask = new CustomTask((g, c, s, t, st) =>
			{
				IPlayable pick = M74.RandomOf(g, c.HandZone.Where(p => BloodFighters.Contains(p.Card.Id)).ToList());
				if (pick == null) return;
				Card card = pick.Card;
				Generic.RemoveFromZone.Invoke(c, pick);
				Minion m = M85.Summon(g, c, s, card);
				if (m == null) return;
				M74.Enchant(g, s, m, "TIME_850e");
				extra?.ApplyTo(m);
				if (attacks) M86.AttackRandomEnemy(g, c, m);
			})
		});

		/// <summary>[WON_053] Runi, Time Explorer and the seven locations from the future.</summary>
		private static void Locations(IDictionary<string, CardDef> cards)
		{
			string[] future = { "WON_053t", "WON_053t2", "WON_053t3", "WON_053t4", "WON_053t5", "WON_053t6", "WON_053t7" };
			cards["WON_053"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] pool = future.Select(Cards.FromId).ToArray();
					Card[] choices = M86.Shuffled(g, pool).Take(3).ToArray();
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices, null);
				})
			});

			// [WON_053t] Outskirts of Lordaeron - Choose a minion. Destroy all minions with less Attack than it.
			cards["WON_053t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion chosen)) return;
					int attack = chosen.AttackDamage;
					foreach (Minion m in M86.AllMinions(c).Where(m => m.AttackDamage < attack).ToList())
						m.Destroy();
				})
			});

			// [WON_053t2] Wind Rider Roost - Summon a random 3-Cost minion. Give it Charge.
			L.Untargeted("WON_053t2", "WON_053t3", "WON_053t4", "WON_053t5", "WON_053t6");
			cards["WON_053t2"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion m = M85.Summon(g, c, s, M86.RandomMinion(g, p => p.Cost == 3));
					if (m != null) M74.Enchant(g, s, m, "WON_053t2e");
				})
			});
			cards["WON_053t2e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Charge) });

			// [WON_053t3] Xenedar - Your next Battlecry this turn triggers twice (EmeraldDreamMechanics.BattlecryTwice).
			cards["WON_053t3"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.AddEnchantmentBlock(g, Cards.FromId(M86.XenedarEnchant), (IPlayable)s, c))
			});
			cards[M86.XenedarEnchant] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = true,
					SingleTask = new CustomTask((g, c, s, t, st) => ((Enchantment)s).Remove())
				}
			});

			// [WON_053t4] The Nighthold - Cast three random Paladin Secrets.
			cards["WON_053t4"] = new CardDef(new Power
			{
				PowerTask = new EnqueueTask(3, SpecificTask.CastRandomSecret(CardClass.PALADIN))
			});

			// [WON_053t5] Valdrakken - Get two random Dragons with +2/+2.
			cards["WON_053t5"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
					{
						IPlayable dragon = M64.AddCopy(c, s, M86.RandomMinion(g, p => p.IsRace(Race.DRAGON)));
						if (dragon != null) M74.Enchant(g, s, dragon, "WON_053t5e");
					}
				})
			});
			cards["WON_053t5e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [WON_053t6] Ruins of Korune - Draw 2 cards. Swap their Costs.
			cards["WON_053t6"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable a = Generic.Draw(c), b = Generic.Draw(c);
					if (a == null || b == null || !(a.Zone is HandZone) || !(b.Zone is HandZone)) return;
					int costA = a.Cost, costB = b.Cost;
					M74.Enchant(g, s, a, "WON_053t6e", costB);
					M74.Enchant(g, s, b, "WON_053t6e", costA);
				})
			});
			cards["WON_053t6e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true } });

			// [WON_053t7] Temple of Earth - Choose a friendly minion. Summon a copy of it with +3 Health and Taunt that can't attack.
			L.Targets("WON_053t7", L.IsFriendlyMinion);
			cards["WON_053t7"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion original)) return;
					Minion copy = M85.Summon(g, c, s, original.Card);
					if (copy != null) M74.Enchant(g, s, copy, "WON_053t7e");
				})
			});
			cards["WON_053t7e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Health_N(3), Effects.TauntEff, new Effect(GameTag.CANT_ATTACK, EffectOperator.SET, 1))
			});
		}
	}
}
