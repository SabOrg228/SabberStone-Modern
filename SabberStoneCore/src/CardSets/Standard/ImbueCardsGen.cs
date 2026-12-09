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
using M = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using MinionPlayFixture = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Imbue — the class Blessings (hero powers whose @ is the imbue count) and the Imbue cards of the
	/// Blessing of the Bronze implements Imbue; Rewind is separate. Malorne the
	/// Waywatcher (EDR_888) is deferred: 10 of the 11 Wild Gods of its pool are not in the engine.
	/// </summary>
	internal static class ImbueCardsGen
	{
		private static readonly Dictionary<PlayReq, int> FriendlyMinion = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static int Level(Controller c) => M.ImbueLevel(c);

		/// <summary>Blessing of the Wisp: summon @ Wisps, then @ damage randomly split among all enemies.</summary>
		private static void WispBlessing(Game g, Controller c, IPlayable source)
		{
			int level = Level(c);
			for (int i = 0; i < level; i++)
				MinionPlayFixture.Summon(g, c, source, Cards.FromId("EDR_851t"));
			for (int i = 0; i < level; i++)
			{
				ICharacter[] enemies = c.Opponent.BoardZone.Where(m => !m.Untouchable && !m.ToBeDestroyed && m.Health > 0)
					.Cast<ICharacter>().Append(c.Opponent.Hero).Where(e => e.Health > 0).ToArray();
				if (enemies.Length == 0)
					break;
				g.OnRandomHappened(true);
				Generic.DamageCharFunc.Invoke(source, enemies[g.Random.Next(enemies.Length)], 1, true);
			}
		}

		private static Power Imbuing(ISimpleTask before = null) => new Power
		{
			PowerTask = before == null ? M.ImbueTask() : ComplexTask.Create(before, M.ImbueTask())
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			Blessings(cards);
			ImbueCards(cards);
		}

		private static void Blessings(IDictionary<string, CardDef> cards)
		{
			// [EDR_851p] Blessing of the Wisp (Mage) - Summon @ Wisps. Deal $@ damage randomly split among all enemies.
			cards["EDR_851p"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => WispBlessing(g, c, (IPlayable)s))
			});

			// [EDR_445p] Blessing of the Dragon (Paladin) - Shuffle two Emerald Portals into your deck.
			// Your Portals summon @-Cost Dragons.
			cards["EDR_445p"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new AddCardTo("EDR_445pt3", EntityType.DECK),
					new AddCardTo("EDR_445pt3", EntityType.DECK))
			});
			// [EDR_445pt3] Emerald Portal - Casts When Drawn. Summon a random @-Cost Dragon.
			ISimpleTask portal = new CustomTask((g, c, s, t, st) =>
				MinionPlayFixture.Summon(g, c, s, MinionPlayFixture.RandomCard(g, p => p.Type == CardType.MINION && p.IsRace(Race.DRAGON) &&
					p.Cost == Level(c))));
			cards["EDR_445pt3"] = new CardDef(new Power { PowerTask = portal, TopdeckTask = portal });

			// [EDR_448p] Blessing of the Wind (Shaman) - Transform a friendly minion into a random one that costs (@) more.
			cards["EDR_448p"] = new CardDef(FriendlyMinion, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion m))
						return;
					Card into = MinionPlayFixture.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == m.Card.Cost + Level(c));
					if (into != null)
						Generic.TransformBlock.Invoke(c, into, m);
				})
			});

			// [EDR_850p] Blessing of the Wolf (Hunter) - Give a random Beast in your hand +@ Attack. It costs (@) less.
			cards["EDR_850p"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable[] beasts = c.HandZone.Where(p => p is Minion && p.Card.IsRace(Race.BEAST)).ToArray();
					if (beasts.Length == 0)
						return;
					g.OnRandomHappened(true);
					IPlayable beast = beasts[g.Random.Next(beasts.Length)];
					int level = Level(c);
					Generic.AddEnchantmentBlock(g, Cards.FromId("EDR_850pe1"), (IPlayable)s, beast, level);
					Generic.AddEnchantmentBlock(g, Cards.FromId("EDR_850pe5"), (IPlayable)s, beast, level);
				})
			});
			cards["EDR_850pe1"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true } });
			cards["EDR_850pe5"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(0)) { UseScriptTag = true } });

			// [EDR_847p] Blessing of the Golem (Druid) - Summon a @/@ Plant Golem.
			// The three 1/1 Plant Golem tokens differ only in art; the first one is used.
			cards["EDR_847p"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.BoardZone.IsFull)
						return;
					int level = Level(c);
					var golem = (Minion)Entity.FromCard(c, Cards.FromId("EDR_847pt2"), new EntityData
					{
						{ GameTag.ZONE, (int)Zone.PLAY },
						{ GameTag.DISPLAYED_CREATOR, s.Id }
					});
					golem.AttackDamage = level;
					golem.BaseHealth = level;
					Generic.SummonBlock.Invoke(g, golem, -1, s);
				})
			});

			// [EDR_449p] Blessing of the Moon (Priest) - Choose a playable Priest minion or spell to add to your hand.
			// It costs (@) less, but is Temporary.
			cards["EDR_449p"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int level = Level(c);
					Card[] choices = M.DiscoverChoices(g, c, p => p.Class == CardClass.PRIEST &&
						(p.Type == CardType.MINION || p.Type == CardType.SPELL) &&
						System.Math.Max(0, p.Cost - level) <= c.RemainingMana, anyClass: true);
					if (choices.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (!(t2 is IPlayable picked) || !(picked.Zone is HandZone))
								return;
							Generic.AddEnchantmentBlock(g2, Cards.FromId("EDR_449e"), (IPlayable)s2, picked, level);
							M.MakeTemporary(g2, s2, picked);
						}));
				})
			});
			cards["EDR_449e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(0)) { UseScriptTag = true } });

			// [END_000p] Blessing of the Bronze (Rogue) - Rewind. Get a random minion from another class. It costs (@) less.
			cards["END_000p"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card card = MinionPlayFixture.RandomCard(g, p => p.Type == CardType.MINION && p.Class != c.HeroClass &&
						p.Class != CardClass.NEUTRAL && p.Class != CardClass.INVALID);
					if (card == null || c.HandZone.IsFull)
						return;
					IPlayable entity = Entity.FromCard(c, card);
					entity[GameTag.DISPLAYED_CREATOR] = s.Id;
					Generic.AddHandPhase.Invoke(c, entity);
					Effects.ReduceCost(Level(c)).ApplyTo(entity);
				})
			});

			// [END_003p] Blessing of the Infinite (Death Knight) - Passive. The first Undead you play each turn gains
			// +@ Attack.
			cards["END_003p"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsRace(Race.UNDEAD),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var power = (IPlayable)s;
						if (power[GameTag.TAG_SCRIPT_DATA_NUM_2] == g.Turn)
							return;
						power[GameTag.TAG_SCRIPT_DATA_NUM_2] = g.Turn;
						Generic.AddEnchantmentBlock(g, Cards.FromId("END_003pe"), power, t, Level(c));
					})
				}
			});
			cards["END_003pe"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true } });
		}

		private static void ImbueCards(IDictionary<string, CardDef> cards)
		{
			// [EDR_871] Spirit Gatherer - Battlecry: Get a Wisp. Imbue your Hero Power.
			cards["EDR_871"] = new CardDef(Imbuing(new AddCardTo("EDR_851t", EntityType.HAND)));

			// [EDR_800] Flutterwing Guardian, [EDR_852] Bitterbloom Knight, [EDR_449] Lunarwing Messenger,
			// [END_001] Jagged Edge of Time - Battlecry: Imbue your Hero Power.
			cards["EDR_800"] = new CardDef(Imbuing());
			cards["EDR_852"] = new CardDef(Imbuing());
			cards["EDR_449"] = new CardDef(Imbuing());
			cards["END_001"] = new CardDef(Imbuing());

			// [EDR_519] Wisprider - Battlecry: Imbue your Hero Power, then trigger it.
			// The replays show the Blessing's own power block right after the imbue (no mana, no exhaust).
			cards["EDR_519"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					M.ImbueTask(),
					new CustomTask((g, c, s, t, st) =>
					{
						HeroPower power = c.Hero.HeroPower;
						if (power.Card.Power?.PowerTask == null)
							return;
						ICharacter target = null;
						if (power.Card.PlayRequirements.ContainsKey(PlayReq.REQ_TARGET_TO_PLAY))
						{
							Minion[] friendly = c.BoardZone.Where(m => !m.Untouchable).ToArray();
							if (friendly.Length == 0)
								return;
							g.OnRandomHappened(true);
							target = friendly[g.Random.Next(friendly.Length)];
						}
						power.ActivateTask(PowerActivation.POWER, target);
					}))
			});

			// [EDR_264] Aegis of Light - Summon a random 2-Cost minion and give it Taunt. Imbue your Hero Power.
			cards["EDR_264"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new CustomTask((g, c, s, t, st) =>
					{
						Card card = MinionPlayFixture.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 2);
						if (card == null || c.BoardZone.IsFull)
							return;
						var minion = (Minion)Entity.FromCard(c, card, new EntityData
						{
							{ GameTag.ZONE, (int)Zone.PLAY },
							{ GameTag.DISPLAYED_CREATOR, s.Id }
						});
						Generic.SummonBlock.Invoke(g, minion, -1, s);
						minion.HasTaunt = true;
					}),
					M.ImbueTask())
			});

			// [EDR_970] Kaldorei Priestess - Battlecry: Give all enemy minions -2 Attack until your next turn.
			// Imbue your Hero Power.
			cards["EDR_970"] = new CardDef(Imbuing(new AddEnchantmentTask("EDR_970e", EntityType.OP_MINIONS)));
			cards["EDR_970e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(-2)),
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					EitherTurn = true,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Enchantment e && e.Creator?.Controller == g.CurrentPlayer)
							RemoveEnchantmentTask.Task.Process(g, c, e, null);
					})
				}
			});

			// [FIR_921] Petal Picker - Battlecry: If you've Imbued your Hero Power twice, draw 2 cards.
			cards["FIR_921"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c[GameTag.IMBUE_COUNT] >= 2)
						new DrawTask(2).Process(g, c, s, t, st);
				})
			});

			// [EDR_860] Resplendent Dreamweaver - Lifesteal. Battlecry: If you've Imbued your Hero Power twice, deal
			// 4 damage to a minion. (Replays: a target is chosen.)
			cards["EDR_860"] = new CardDef(MinionPlayFixture.MinionTargetIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion m && c[GameTag.IMBUE_COUNT] >= 2)
						Generic.DamageCharFunc.Invoke((IPlayable)s, m, 4, false);
				})
			})
			{
				TargetingAvailability = (c, card) => c[GameTag.IMBUE_COUNT] >= 2
			};
		}
	}
}
