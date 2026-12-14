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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// subsystem A: the StarCraft factions. A card belongs to a faction by its own tag (3457 Zerg,
	/// 3469 Protoss, as Spawning Pool and Warp Gate of already read them); a card of any type can carry it
	/// (Nydus Worm drew Spawning Pool and Kerrigan in a replay). "Your Protoss minions cost (1) less this game" is an
	/// enchantment on the controller with a hand aura, one per effect so they stack (as the Librams of DrawAndTargetFixture);
	/// "your next Protoss card this turn" an aura removed by the first such card or at the end of the turn (DiscardFixture TSC_936).
	/// </summary>
	internal static class StarCraftCardsGen
	{
		internal const GameTag Zerg = (GameTag)3457;
		internal const GameTag Terran = (GameTag)3458;
		internal const GameTag Protoss = (GameTag)3469;

		internal static bool IsZerg(Card card) => card[Zerg] == 1;
		internal static bool IsProtoss(Card card) => card[Protoss] == 1;
		internal static int FactionMask(Card card) =>
			(card[Zerg] > 0 ? 1 : 0) | (card[Terran] > 0 ? 2 : 0) | (card[Protoss] > 0 ? 4 : 0);

		private static readonly SelfCondition ProtossCard = new SelfCondition(p => IsProtoss(p.Card));
		private static readonly SelfCondition ProtossMinion = new SelfCondition(p => p is Minion && IsProtoss(p.Card));
		private static readonly SelfCondition ProtossSpell = new SelfCondition(p => p is Spell && IsProtoss(p.Card));

		private static List<Minion> OtherZerg(Controller c, IEntity source) =>
			M74.Row(c).Where(m => m != source && IsZerg(m.Card) && !m.ToBeDestroyed).ToList();

		/// <summary>Draws up to <paramref name="n"/> random cards of the deck that match; returns those that reached the hand.</summary>
		internal static List<IPlayable> DrawMatching(Game g, Controller c, int n, Func<Card, bool> filter)
		{
			var drawn = new List<IPlayable>();
			for (int i = 0; i < n; i++)
			{
				List<IPlayable> pool = c.DeckZone.Where(p => filter(p.Card)).ToList();
				if (pool.Count == 0)
					break;
				g.OnRandomHappened(pool.Count > 1);
				IPlayable card = Generic.Draw(c, pool[g.Random.Next(pool.Count)]);
				if (card != null && card.Zone == c.HandZone)
					drawn.Add(card);
			}
			return drawn;
		}

		private static void GetRandomProtossMinions(Game g, Controller c, IEntity s, int n)
		{
			for (int i = 0; i < n; i++)
				M85.AddToHand(c, s, M63.RandomCard(g, p => p.Type == CardType.MINION && IsProtoss(p)));
		}

		/// <summary>Larva and the transformed Larva: become a random Zerg minion, keeping the transforming enchantment.</summary>
		private static void Morph(Game g, Controller c, IPlayable larva)
		{
			if (larva == null || larva.Zone?.Type != Zone.HAND)
				return;
			Card zerg = M63.RandomCard(g, p => p.Type == CardType.MINION && IsZerg(p) && p.Id != larva.Card.Id);
			if (zerg == null)
				return;
			new ChangeEntityTask(zerg.Id, EntityType.TARGET).Process(g, c, larva, larva);
			if (!larva.AppliedEnchantments?.Any(e => e.Card.Id == "SC_003te") ?? true)
				Generic.AddEnchantmentBlock(g, Cards.FromId("SC_003te"), larva, larva);
		}

		private static CardDef ProtossDiscountThisGame() => new CardDef(new Power
		{
			Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Condition = ProtossMinion }
		});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// ---------------- Zerg ----------------

			// [SC_002] Infestor - Deathrattle: Your Zerg minions have +1 Attack for the rest of the game.
			cards["SC_002"] = new CardDef(new Power { DeathrattleTask = new AddEnchantmentTask("SC_002e", EntityType.CONTROLLER) });
			cards["SC_002e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.BOARD, Effects.Attack_N(1)) { Condition = new SelfCondition(p => IsZerg(p.Card)) }
			});

			// [SC_003] Hive Queen - At the end of your turn, get a Larva that transforms into random Zerg minions.
			cards["SC_003"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) => M85.AddToHand(c, s, Cards.FromId("SC_003t")))
				}
			});
			// [SC_003t] Larva - Each turn this is in your hand, transform it into a random Zerg minion.
			// Replay: the Larva got at the end of turn 20 triggers on the owner's next turn (22) and the result keeps
			// SC_003te (as Shifter Zerus OG_123 / OG_123e).
			cards["SC_003t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerActivation = TriggerActivation.HAND,
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) => Morph(g, c, (IPlayable)s))
				}
			});
			cards["SC_003te"] = new CardDef(new Power
			{
				Enchant = new Enchant(GameTag.SHIFTING_MINION, EffectOperator.SET, 1) { RemoveWhenPlayed = true },
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Enchantment e && e.Target is IPlayable larva && larva.Card.Id != "SC_003t")
							Morph(g, c, larva);
					})
				}
			});

			// [SC_008] Hydralisk - Battlecry: Deal 2 damage to a random enemy. Repeat for each other Zerg minion you control.
			cards["SC_008"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int times = 1 + OtherZerg(c, s).Count;
					for (int i = 0; i < times; i++)
					{
						List<ICharacter> enemies = M85.Enemies(c);
						if (enemies.Count == 0)
							return;
						g.OnRandomHappened(enemies.Count > 1);
						M85.Hit(s, enemies[g.Random.Next(enemies.Count)], 2, false);
					}
				})
			});

			// [SC_012] Roach - When you draw this, get a copy of it. Battlecry: If you control another Zerg minion, gain +1/+2.
			cards["SC_012"] = new CardDef(new Power
			{
				TopdeckTask = new CopyTask(EntityType.SOURCE, Zone.HAND),
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (OtherZerg(c, s).Count > 0)
						Generic.AddEnchantmentBlock(g, Cards.FromId("SC_012e"), (IPlayable)s, s);
				})
			});
			cards["SC_012e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2)) });

			// [SC_015] Nydus Worm - Draw two Zerg cards. They cost (1) less.
			cards["SC_015"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable card in DrawMatching(g, c, 2, IsZerg))
						Generic.AddEnchantmentBlock(g, Cards.FromId("GBL_003e"), (IPlayable)s, card);
				})
			});
			if (!cards.ContainsKey("GBL_003e"))
				cards["GBL_003e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });

			// [SC_018] Viper - Battlecry: Summon a minion from your opponent's hand. Your other Zerg minions gain Reborn
			// and attack it.
			cards["SC_018"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> minions = c.Opponent.HandZone.Where(p => p is Minion).ToList();
					if (minions.Count == 0 || c.Opponent.BoardZone.IsFull)
						return;
					g.OnRandomHappened(minions.Count > 1);
					var stolen = (Minion)minions[g.Random.Next(minions.Count)];
					Generic.RemoveFromZone(c.Opponent, stolen);
					Generic.SummonBlock.Invoke(g, stolen, -1, s);
					if (stolen.Zone?.Type != Zone.PLAY)
						return;
					foreach (Minion zerg in OtherZerg(c, s))
					{
						zerg[GameTag.REBORN] = 1;
						if (stolen.Zone?.Type != Zone.PLAY || stolen.ToBeDestroyed || zerg.ToBeDestroyed || zerg.Zone?.Type != Zone.PLAY)
							continue;
						EventMetaData outer = g.CurrentEventData;
						Generic.AttackBlock.Invoke(c, zerg, stolen, true, false);
						c.NumOptionsPlayedThisTurn--;
						g.CurrentEventData = outer;
					}
				})
			});

			// [SC_022] Mutalisk - Also damages minions next to whomever this attacks (and the enemy hero if a neighbor
			// is missing). One hit on the hero for each missing neighbour is not shown by any replay: the hero is hit once.
			cards["SC_022"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(g.CurrentEventData?.EventTarget is Minion defender) || !(defender.Zone is BoardZone))
							return;
						var self = (Minion)s;
						List<Minion> neighbours = defender.GetAdjacentMinions().ToList();
						foreach (Minion adj in neighbours)
							adj.TakeDamage(self, self.AttackDamage);
						int pos = defender.ZonePosition, count = defender.Zone.Count;
						bool missing = pos == 0 || pos == count - 1;
						if (missing)
							c.Opponent.Hero.TakeDamage(self, self.AttackDamage);
					})
				}
			});

			// ---------------- Protoss ----------------

			// [SC_750] Chrono Boost - Draw 2 Protoss cards. Summon a 3/4 Zealot with Charge.
			cards["SC_750"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					DrawMatching(g, c, 2, IsProtoss);
					M85.Summon(g, c, s, Cards.FromId("SC_751t"));
				})
			});

			// [SC_753] Photon Cannon - Deal 3 damage. If this kills a minion, your Protoss minions cost (1) less this game.
			cards["SC_753"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(3, EntityType.TARGET, true),
					new CustomTask((g, c, s, t, st) =>
					{
						if (t is Minion m && (m.ToBeDestroyed || m.Health <= 0))
							Generic.AddEnchantmentBlock(g, Cards.FromId("SC_755e"), (IPlayable)s, c);
					}))
			});

			// [SC_764] Sentry - Lifesteal. Deathrattle: Your Protoss minions cost (1) less this game.
			// Both share SC_755e Psionic Power (the snapshot has no own enchantment for either).
			cards["SC_764"] = new CardDef(new Power { DeathrattleTask = new AddEnchantmentTask("SC_755e", EntityType.CONTROLLER) });
			cards["SC_755e"] = ProtossDiscountThisGame();

			// [SC_755] Construct Pylons - Your next Protoss card this turn costs (2) less.
			cards["SC_755"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("SC_755e2", EntityType.CONTROLLER) });
			cards["SC_755e2"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
				{
					Condition = ProtossCard,
					RemoveTrigger = (TriggerType.PLAY_CARD, ProtossCard)
				},
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task }
			});

			// [SC_759] Shield Battery - Gain 6 Armor. Your next Protoss spell costs (2) less.
			cards["SC_759"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(new ArmorTask(6), new AddEnchantmentTask("SC_759e", EntityType.CONTROLLER))
			});
			cards["SC_759e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
				{
					Condition = ProtossSpell,
					RemoveTrigger = (TriggerType.CAST_SPELL, ProtossSpell)
				}
			});

			// [SC_757] Hallucination - Summon a copy of a friendly Protoss minion. It takes double damage.
			cards["SC_757"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 },
				{ PlayReq.REQ_NUM_MINION_SLOTS, 1 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion original) || !IsProtoss(original.Card) || c.BoardZone.IsFull)
						return;
					Minion copy = M85.Summon(g, c, s, original.Card);
					if (copy != null)
						Generic.AddEnchantmentBlock(g, Cards.FromId("SC_757e"), (IPlayable)s, copy);
				})
			}) { TargetingPredicate = target => target is Minion m && IsProtoss(m.Card) };
			// [SC_757e] Takes double damage: a PREDAMAGE trigger on the enchanted minion doubles the incoming amount.
			cards["SC_757e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.PREDAMAGE)
				{
					TriggerSource = TriggerSource.ENCHANTMENT_TARGET,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (g.CurrentEventData != null)
							g.CurrentEventData.EventNumber *= 2;
					})
				}
			});

			// [SC_762] Mothership - Taunt. Battlecry and Deathrattle: Get two random Protoss minions.
			cards["SC_762"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => GetRandomProtossMinions(g, c, s, 2)),
				DeathrattleTask = new CustomTask((g, c, s, t, st) => GetRandomProtossMinions(g, c, s, 2))
			});

			// [SC_783] Void Ray - Rush, Divine Shield. Battlecry: If this costs (0), gain +2/+2. "Costs" is the cost it
			// was played for (TAG_LAST_KNOWN_COST_IN_HAND, as DrawAndTargetFixture Libram of Clarity).
			cards["SC_783"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is Playable p && p.PlayedManaCost == 0)
						Generic.AddEnchantmentBlock(g, Cards.FromId("SC_783e"), (IPlayable)s, s);
				})
			});
			cards["SC_783e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2)) });
		}
	}
}
