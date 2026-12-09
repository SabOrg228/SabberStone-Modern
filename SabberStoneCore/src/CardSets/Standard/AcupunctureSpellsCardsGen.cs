// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Spells (Acupuncture, The Light! It Burns!, Go with the Flow, Frozen Buckler,
	/// Bladestorm, Sigil of the Seas, Shadow Word: Ruin, Windchill, Capture Coldtooth Mine, Overgrowth, Wing Welding,
	/// Snowed In, Altar of Fire, Arkonite Revelation, Mend, Infested Breath, Press the Advantage, Contingency,
	/// Twin Slice, Scale of Onyxia, Overgrown Beanstalk, Precursory Strike).
	/// </summary>
	internal static class AcupunctureSpellsCardsGen
	{
		/// <summary>Bladestorm passes before giving up when nothing dies (a minion that keeps healing itself).</summary>
		internal const int BladestormMaxPasses = 60;

		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static List<Minion> LiveMinions(Controller c) =>
			c.BoardZone.Concat(c.Opponent.BoardZone).Where(m => !(m is Location) && !m.ToBeDestroyed).ToList();

		/// <summary>A random card among those with the lowest (or highest) cost; null for an empty list.</summary>
		private static IPlayable ByCost(Game g, IEnumerable<IPlayable> cards, bool highest)
		{
			List<IPlayable> list = cards.ToList();
			if (list.Count == 0)
				return null;
			int cost = highest ? list.Max(p => p.Cost) : list.Min(p => p.Cost);
			List<IPlayable> tied = list.Where(p => p.Cost == cost).ToList();
			if (tied.Count == 1)
				return tied[0];
			g.OnRandomHappened(true);
			return tied[g.Random.Next(tied.Count)];
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [VAC_419] Acupuncture - Deal $4 damage to both heroes.
			cards["VAC_419"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(4, EntityType.HERO, true),
					new DamageTask(4, EntityType.OP_HERO, true))
			});

			// [REV_249] The Light! It Burns! - Deal damage to a minion equal to its Attack. (No $: Spell Damage does not apply.)
			cards["REV_249"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion m && m.AttackDamage > 0)
						Generic.DamageCharFunc.Invoke((IPlayable)s, m, m.AttackDamage, false);
				})
			});

			// [VAC_428] Go with the Flow - Choose a minion. If it's an enemy, Freeze it. If it's friendly, give it Spell Damage +1.
			cards["VAC_428"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion m))
						return;
					if (m.Controller != c)
						m.IsFrozen = true;
					else
						Generic.AddEnchantmentBlock(g, Cards.FromId("VAC_428e"), (IPlayable)s, m);
				})
			});
			cards["VAC_428e"] = new CardDef(new Power { Enchant = new Enchant(GameTag.SPELLPOWER, EffectOperator.ADD, 1) });

			// [AV_109] Frozen Buckler - Gain 10 Armor. At the start of your next turn, lose 5 Armor.
			// Replays: AV_109e sits on the player; its trigger lowers ARMOR by 5 and the enchantment goes away.
			cards["AV_109"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new ArmorTask(10),
					new AddEnchantmentTask("AV_109e", EntityType.CONTROLLER))
			});
			cards["AV_109e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = ComplexTask.Create(
						new CustomTask((g, c, s, t, st) => c.Hero.Armor = Math.Max(0, c.Hero.Armor - 5)),
						RemoveEnchantmentTask.Task)
				}
			});

			// [BT_117] Bladestorm - Deal $1 damage to all minions. Repeat until one dies.
			// Stops when a pass changes nothing (every minion Immune) and after BladestormMaxPasses passes.
			cards["BT_117"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int pass = 0; pass < BladestormMaxPasses; pass++)
					{
						List<Minion> minions = LiveMinions(c);
						if (minions.Count == 0)
							return;
						bool changed = false;
						foreach (Minion m in minions)
						{
							bool shield = m.HasDivineShield;
							int dealt = Generic.DamageCharFunc.Invoke((IPlayable)s, m, 1, true);
							changed |= dealt > 0 || shield != m.HasDivineShield;
						}
						if (!changed || c.BoardZone.Concat(c.Opponent.BoardZone).Any(m => m.ToBeDestroyed))
							return;
					}
				})
			});

			// [CATA_528] Sigil of the Seas - At the start of your next turn, summon a 3/3 Naga with Taunt.
			// Sigil pattern of DrawAndTargetFixture: the spell's own trigger, removed after it fires.
			cards["CATA_528"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new SummonTask("CATA_528t"),
					RemoveAfterTriggered = true
				}
			});

			// [EX1_197] Shadow Word: Ruin - Destroy all minions with 5 or more Attack.
			cards["EX1_197"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new IncludeTask(EntityType.ALLMINIONS),
					new FilterStackTask(new SelfCondition(me => me is Minion m && !(m is Location) && m.AttackDamage >= 5)),
					new DestroyTask(EntityType.STACK))
			});

			// [AV_266] Windchill - Freeze a minion. Draw a card.
			cards["AV_266"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(ComplexTask.Freeze(EntityType.TARGET), new DrawTask())
			});

			// [AV_295] Capture Coldtooth Mine - Choose One - Draw your lowest Cost card; or Draw your highest Cost card.
			cards["AV_295"] = new CardDef(new Power());
			cards["AV_295a"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable card = ByCost(g, c.DeckZone, false);
					if (card != null)
						Generic.Draw(c, card);
				})
			});
			cards["AV_295b"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable card = ByCost(g, c.DeckZone, true);
					if (card != null)
						Generic.Draw(c, card);
				})
			});

			// [BT_130] Overgrowth - Gain two empty Mana Crystals.
			cards["BT_130"] = new CardDef(new Power { PowerTask = new ManaCrystalEmptyTask(2) });

			// [TTN_463] Wing Welding - Discard your highest Cost card. Deal damage equal to its Cost to all minions.
			cards["TTN_463"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable card = ByCost(g, c.HandZone, true);
					if (card == null)
						return;
					int cost = card.Cost;
					Generic.DiscardBlock.Invoke(c, card);
					if (cost <= 0)
						return;
					foreach (Minion m in LiveMinions(c))
						Generic.DamageCharFunc.Invoke((IPlayable)s, m, cost, false);
				})
			});

			// [AV_322] Snowed In - Destroy a damaged minion. Freeze all other minions.
			cards["AV_322"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_DAMAGED_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					new DestroyTask(EntityType.TARGET).Process(g, c, s, t, st);
					foreach (Minion m in c.BoardZone.Concat(c.Opponent.BoardZone).Where(m => m != t && !(m is Location)).ToList())
						m.IsFrozen = true;
				})
			});

			// [BAR_913] Altar of Fire - Destroy the top 3 cards of each deck.
			cards["BAR_913"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Controller p in new[] { c, c.Opponent })
						for (int i = 0; i < 3 && p.DeckZone.Count > 0; i++)
						{
							IPlayable destroyed = p.DeckZone.Remove(p.DeckZone.TopCard);
							p.GraveyardZone.Add(CeaselessCardsGen.RecordDestroyedCard(g, destroyed));
						}
				})
			});

			// [GDB_852] Arkonite Revelation - Draw a card. If it's a spell, it costs (1) less.
			// The server's enchantment is hidden in the replays; the -1 uses SW_041e2 (reduce cost by 1).
			cards["GDB_852"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = Generic.Draw(c);
					if (drawn is Spell && drawn.Zone == c.HandZone)
						Generic.AddEnchantmentBlock(g, Cards.FromId("SW_041e2"), (IPlayable)s, drawn);
				})
			});

			// [CATA_302] Mend - Restore a minion to full Health. Draw a card.
			cards["CATA_302"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(new HealFullTask(EntityType.TARGET), new DrawTask())
			});

			// [EDR_814] Infested Breath - Deal $2 damage. Summon a 0/2 Leech.
			cards["EDR_814"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.TARGET, true),
					new SummonTask("EDR_810t"))
			});

			// [EDR_810t] Bloated Leech - At the end of your turn, your hero steals 1 Health from the lowest Health enemy.
			// Replays: no damage or healing; EDR_810e lowers the enemy's Health by 1 and EDR_810e2 raises the hero's by 1.
			cards["EDR_810t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						ICharacter victim = TriggersCardsGen.LowestHealthEnemy(g, c);
						// Hideous Husk (EDR_810): each one steals 1 more Health, counted at the moment of the steal.
						int amount = 1 + AstralAutomatonCardsGen.CountOnBoard(c, "EDR_810");
						for (int i = 0; i < amount; i++)
						{
							Generic.AddEnchantmentBlock(g, Cards.FromId("EDR_810e"), (IPlayable)s, victim);
							Generic.AddEnchantmentBlock(g, Cards.FromId("EDR_810e2"), (IPlayable)s, c.Hero);
						}
					})
				}
			});
			cards["EDR_810e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(-1)) });
			cards["EDR_810e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(1)) });

			// [END_007] Press the Advantage - Deal $1 damage. Give your hero +1 Attack this turn. Draw 1 card. Gain 1 Armor.
			cards["END_007"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(1, EntityType.TARGET, true),
					new AddEnchantmentTask("END_007e1", EntityType.HERO),
					new DrawTask(),
					new ArmorTask(1))
			});
			cards["END_007e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) { IsOneTurnEffect = true } });

			// [TIME_023] Contingency - Draw the bottom two cards from your deck.
			cards["TIME_023"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2 && c.DeckZone.Count > 0; i++)
						Generic.Draw(c, c.DeckZone[0]);
				})
			});

			// [BT_175] Twin Slice - Give your hero +2 Attack this turn. Add 'Second Slice' to your hand.
			cards["BT_175"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("BT_175e", EntityType.HERO),
					new AddCardTo("BT_175t", EntityType.HAND))
			});
			cards["BT_175t"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("BT_175e", EntityType.HERO) });
			cards["BT_175e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) { IsOneTurnEffect = true } });

			// [ONY_021] Scale of Onyxia - Fill your board with 2/1 Whelps with Rush.
			cards["ONY_021"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = c.BoardZone.Count; i < c.BoardZone.MaxSize && !c.BoardZone.IsFull; i++)
						new SummonTask("ONY_001t").Process(g, c, s, t, st);
				})
			});

			// [MIS_301] Overgrown Beanstalk - Summon a 2/2 Treant. Draw a card for each Treant you control.
			cards["MIS_301"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new SummonTask("MIS_301t"),
					new CustomTask((g, c, s, t, st) =>
					{
						int n = c.BoardZone.Count(m => SelfCondition.IsTreant.Eval(m));
						for (int i = 0; i < n; i++)
							Generic.Draw(c);
					}))
			});

			// [TIME_750] Precursory Strike - Deal $3 damage. If you're holding a minion that costs (5) or more, draw a minion.
			cards["TIME_750"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(3, EntityType.TARGET, true),
					new CustomTask((g, c, s, t, st) =>
					{
						if (c.HandZone.Any(p => p is Minion && p.Cost >= 5))
							ComplexTask.DrawFromDeck(1, SelfCondition.IsMinion).Process(g, c, s, t, st);
					}))
			});
		}
	}
}
