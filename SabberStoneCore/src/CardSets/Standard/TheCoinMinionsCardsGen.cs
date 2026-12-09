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
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using P64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using P66 = SabberStoneCore.CardSets.Standard.RewindCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class TheCoinMinionsCardsGen
	{
		private const int FireSpellSchool = 2, HolySpellSchool = 5;

		private const string Coin = "GAME_005";

		private static readonly Dictionary<PlayReq, int> EnemyMinionIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static bool IsSpell(IPlayable p) => p.Card.Type == CardType.SPELL;

		private static bool IsSchoolSpell(IPlayable p, int school) => IsSpell(p) && p.Card[GameTag.SPELL_SCHOOL] == school;

		/// <summary>Bottom of the deck is the index 0 of the zone.</summary>
		private static void PutOnBottom(Controller c, IPlayable card)
		{
			if (card.Zone != null)
				Generic.RemoveFromZone.Invoke(c, card);
			if (!c.DeckZone.IsFull)
				c.DeckZone.Add(card, 0);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [BE_285] Grafted Knight - Lifesteal
			cards["BE_285"] = new CardDef();

			// [BT_722] Guardian Augmerchant - Battlecry: Deal 1 damage to a minion and give it Divine Shield.
			cards["BT_722"] = new CardDef(M63.MinionTargetIfAvailable, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(1, EntityType.TARGET),
					new SetGameTagTask(GameTag.DIVINE_SHIELD, 1, EntityType.TARGET))
			});

			// [GDB_132] Relentless Wrathguard - Battlecry: Deal 2 damage to an enemy minion. If it dies, Discover a Demon.
			cards["GDB_132"] = new CardDef(EnemyMinionIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion m))
						return;
					Generic.DamageCharFunc.Invoke((IPlayable)s, m, 2, false);
					if (m.ToBeDestroyed)
						M63.Discover(p => p.Type == CardType.MINION && p.IsRace(Race.DEMON)).Process(g, c, s, t, st);
				})
			});

			// [GDB_862] Galactic Crusader - Taunt. Deathrattle: Get two random Holy spells. They cost (3) less.
			cards["GDB_862"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
					{
						Card card = M63.RandomCard(g, p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == HolySpellSchool);
						IPlayable spell = P66.AddToHand(c, s, card);
						if (spell != null)
							Effects.ReduceCost(3).ApplyTo(spell);
					}
				})
			});

			// [JAIL_399] Imp Gang Stooge - Taunt. Deathrattle: Put two 8/8 Demons with Taunt and Lifesteal on the bottom of your deck.
			cards["JAIL_399"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
					{
						IPlayable imp = Entity.FromCard(c, Cards.FromId("JAIL_399t1"));
						imp[GameTag.DISPLAYED_CREATOR] = s.Id;
						PutOnBottom(c, imp);
					}
				})
			});
			cards["JAIL_399t1"] = new CardDef();

			// [RLK_957] Wailing Banshee - Deathrattle: Give a random friendly Undead +2/+1.
			cards["RLK_957"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					M74.Enchant(g, s, M74.RandomOf(g, M74.Row(c).Where(m => m != s && m.Card.IsRace(Race.UNDEAD)).ToList()),
						"RLK_957e"))
			});
			cards["RLK_957e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) });

			// [SCH_160] Wandmaker - Battlecry: Add a 1-Cost spell from your class to your hand.
			cards["SCH_160"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					M63.AddToHand(c, s, M63.RandomCard(g, p => p.Type == CardType.SPELL && p.Cost == 1 && p.Class == c.HeroClass)))
			});

			// [SW_434] Loan Shark - Battlecry: Give your opponent a Coin. Deathrattle: You get two.
			cards["SW_434"] = new CardDef(new Power
			{
				PowerTask = new AddCardTo(Coin, EntityType.OP_HAND),
				DeathrattleTask = new AddCardTo(Coin, EntityType.HAND, 2)
			});

			// [TSC_632] Click-Clocker - Divine Shield. Battlecry: Give a random Mech in your hand +1/+1.
			cards["TSC_632"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					M74.Enchant(g, s, M74.RandomOf(g, c.HandZone.Where(p => M74.IsMinionOf(p, Race.MECHANICAL)).ToList()),
						"TSC_632e"))
			});
			cards["TSC_632e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [TTN_468] Steam Guardian - Battlecry: Draw a spell. Reduce the Cost of a random Fire spell in your hand by (1).
			cards["TTN_468"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					M74.DrawWhere(g, c, IsSpell);
					M74.Enchant(g, s, M74.RandomOf(g, c.HandZone.Where(p => IsSchoolSpell(p, FireSpellSchool)).ToList()), "TTN_468e");
				})
			});
			cards["TTN_468e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });

			// [TLC_461] Scrappy Scavenger - Battlecry: Discover a card with Cost equal to your remaining Mana Crystals.
			cards["TLC_461"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int mana = c.RemainingMana;
					Card[] offers = P64.DiscoverChoices(g, c, p => p.Cost == mana);
					if (offers.Length > 0)
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers, null);
				})
			});

			// [TOY_391] Caricature Artist - Battlecry: Draw a minion that costs (5) or more. Give it a funny mustache!
			cards["TOY_391"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					M74.Enchant(g, s, M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION && p.Cost >= 5), "TOY_391e"))
			});
			cards["TOY_391e"] = new CardDef(new Power { Enchant = new Enchant() });

			// [ETC_536] Audio Splitter - Deathrattle: Copy the highest Cost spell in your hand.
			cards["ETC_536"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> spells = c.HandZone.Where(IsSpell).ToList();
					if (spells.Count == 0 || c.HandZone.IsFull)
						return;
					int highest = spells.Max(p => p.Cost);
					IPlayable pick = M74.RandomOf(g, spells.Where(p => p.Cost == highest).ToList());
					Generic.Copy(c, s, pick, Zone.HAND);
				})
			});

			// [BT_131] Ysiel Windsinger - Battlecry: Your spells cost (1) this turn.
			cards["BT_131"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("BT_131e", EntityType.CONTROLLER) });
			cards["BT_131e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.SetCost(1)) { Condition = SelfCondition.IsSpell },
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task }
			});

			// [BT_307] Darkglare - Battlecry: If your hero took damage this turn, refresh 3 Mana Crystals.
			cards["BT_307"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.Hero.DamageTakenThisTurn > 0)
						c.UsedMana = Math.Max(0, c.UsedMana - 3);
				})
			});

			// [CORE_DMF_511] Foxy Fraud - Battlecry: Your next Combo card this turn costs (2) less.
			// As Preparation (EX1_145o): a one-turn player enchantment DMF_511e with a hand aura.
			cards["CORE_DMF_511"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("DMF_511e", EntityType.CONTROLLER)
			});
			cards["DMF_511e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
				{
					Condition = SelfCondition.IsComboCard,
					RemoveTrigger = (TriggerType.PLAY_CARD, SelfCondition.IsComboCard)
				}
			});

			// [ETC_359] Flowrider - Battlecry: If you're Overloaded, Discover a spell from your deck.
			cards["ETC_359"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.OverloadLocked > 0)
						P64.DiscoverFromDeck(g, c, s, IsSpell, null);
				})
			});

			// [ETC_375] Peaceful Piper - Choose One - Draw a Beast; or Discover a Beast.
			cards["ETC_375"] = new CardDef(new Power());
			cards["ETC_375a"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M74.DrawWhere(g, c, p => M74.IsMinionOf(p, Race.BEAST)))
			});
			cards["ETC_375b"] = new CardDef(new Power
			{
				PowerTask = M63.Discover(p => p.Type == CardType.MINION && p.IsRace(Race.BEAST))
			});

			// [RLK_217] Scourge Illusionist - Deathrattle: Add a 4/4 copy of another Deathrattle minion in your deck to your
			// hand. It costs (4) less.
			cards["RLK_217"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.HandZone.IsFull)
						return;
					IPlayable pick = M74.RandomOf(g, c.DeckZone.Where(p => p.Card.Type == CardType.MINION && p.Card.Deathrattle).ToList());
					if (pick == null)
						return;
					IPlayable copy = Generic.Copy(c, s, pick, Zone.HAND);
					if (copy?.Zone?.Type != Zone.HAND)
						return;
					M74.Enchant(g, s, copy, "RLK_217e");
					M74.Enchant(g, s, copy, "RLK_217e2");
				})
			});
			cards["RLK_217e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(4), Effects.SetMaxHealth(4)) });
			cards["RLK_217e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(4)) });

			// [SW_032] Granite Forgeborn - Battlecry: Reduce the Cost of Elementals in your hand and deck by (1).
			cards["SW_032"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable p in c.HandZone.ToList().Concat(c.DeckZone.ToList()).Where(p => M74.IsMinionOf(p, Race.ELEMENTAL)))
						M74.Enchant(g, s, p, "SW_032e");
				})
			});
			cards["SW_032e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });

			// [TIME_730] Kaldorei Cultivator - Battlecry: Discover 2 Beasts. Put them on the bottom of your deck with +5/+5.
			// Two Discovers in a row; each pick is moved from the offer to the bottom of the deck.
			cards["TIME_730"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
					{
						Card[] offers = P64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.IsRace(Race.BEAST));
						if (offers.Length == 0)
							continue;
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers,
							new CustomTask((g2, c2, s2, t2, st2) =>
							{
								if (c2.DeckZone.IsFull || !(t2 is Minion beast))
									return;
								PutOnBottom(c2, beast);
								M74.Enchant(g2, s2, beast, "TIME_730e");
							}));
					}
				})
			});
			cards["TIME_730e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(5)) });

			// [GDB_461] Astral Vigilant - Battlecry: Get a copy of the last Draenei you played.
			cards["GDB_461"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = c.PlayHistory.Count - 1; i >= 0; i--)
					{
						Card played = c.PlayHistory[i].SourceCard;
						if (played.Type != CardType.MINION || !played.IsRace(Race.DRAENEI))
							continue;
						M63.AddToHand(c, s, played);
						return;
					}
				})
			});

			// [TLC_EVENT_402] Staff of the Endbringer - Deathrattle: Destroy all minions.
			cards["TLC_EVENT_402"] = new CardDef(new Power { DeathrattleTask = new DestroyTask(EntityType.ALLMINIONS) });

			// [MEND_301] Spiritspeaker - Battlecry: Choose an Animal Companion to summon.
			cards["MEND_301"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.SUMMON,
						new[] { Cards.FromId("NEW1_034"), Cards.FromId("NEW1_033"), Cards.FromId("NEW1_032") }, null))
			});

			// [AV_222] Spammy Arcanist - Battlecry: Deal 1 damage to all other minions. If any die, repeat this.
			// At most 14 passes, as Defile (the cap bounds memory use).
			cards["AV_222"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int pass = 0; pass < 14; pass++)
					{
						List<Minion> others = M74.Row(c).Concat(M74.Row(c.Opponent)).Where(m => m != s).ToList();
						if (others.Count == 0)
							return;
						foreach (Minion m in others)
							Generic.DamageCharFunc.Invoke((IPlayable)s, m, 1, false);
						g.DeathProcessingAndAuraUpdate();
						if (others.All(m => m.Zone?.Type == Zone.PLAY))
							return;
					}
				})
			});
		}
	}
}
