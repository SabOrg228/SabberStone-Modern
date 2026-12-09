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

namespace SabberStoneCore.CardSets.Standard
{
	internal static class VolumeCardsGen
	{
		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private const int ShadowSpellSchool = 6;

		/// <summary>A minion summoned to the right; null when there is no card, no room or it did not stay.</summary>
		private static Minion SummonMinion(Game g, Controller c, IEntity source, Card card)
		{
			if (card == null || c.BoardZone.IsFull)
				return null;
			var minion = (Minion)Entity.FromCard(c, card, new EntityData
			{
				{ GameTag.ZONE, (int)Zone.PLAY },
				{ GameTag.DISPLAYED_CREATOR, source.Id }
			});
			Generic.SummonBlock.Invoke(g, minion, -1, source);
			return minion.Zone?.Type == Zone.PLAY ? minion : null;
		}

		/// <summary>
		/// Rank of a ranked spell (0, 1, 2): never lower than the card's own rank and, since a card that reached the hand
		/// after the turn started is only upgraded at the next turn start, never lower than the Mana the player has now.
		/// </summary>
		internal static int RankOf(Controller c, int own) => Math.Max(own, c.BaseMana >= 10 ? 2 : c.BaseMana >= 5 ? 1 : 0);

		/// <summary>
		/// "Upgrades when you have 5 / 10 Mana": in hand the card becomes the rank its owner's Mana crystals allow
		/// (replays: CHANGE_ENTITY BAR_319 to BAR_319t when the Mana reached 5).
		/// </summary>
		internal static Trigger RankUp(string[] ranks) => new Trigger(TriggerType.TURN_START)
		{
			TriggerActivation = TriggerActivation.HAND,
			SingleTask = new CustomTask((g, c, s, t, st) =>
			{
				int rank = c.BaseMana >= 10 ? 2 : c.BaseMana >= 5 ? 1 : 0;
				if (rank > Array.IndexOf(ranks, s.Card.Id))
					new ChangeEntityTask(ranks[rank]).Process(g, c, s, t, st);
			})
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [WW_818] Cactus Construct - Discover a 2-Cost minion. Summon a 1/2 copy of it.
			cards["WW_818"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = P64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.Cost == 2);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 is Minion m && m.Zone?.Type == Zone.PLAY)
								M74.Enchant(g2, s2, m, "WW_818e");
						}));
				})
			});
			cards["WW_818e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(1), Effects.SetMaxHealth(2)) });

			// [BAR_314] Condemn (Rank 1) - Deal $1 damage to all enemy minions. (Upgrades when you have 5 Mana.)
			// [BAR_314t] Condemn (Rank 2) - Deal $2 damage to all enemy minions. (Upgrades when you have 10 Mana.)
			// [BAR_314t2] Condemn (Rank 3) - Deal $3 damage to all enemy minions.
			string[] condemn = { "BAR_314", "BAR_314t", "BAR_314t2" };
			for (int rank = 0; rank < condemn.Length; rank++)
			{
				int own = rank;
				cards[condemn[rank]] = new CardDef(new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) =>
						new DamageTask(RankOf(c, own) + 1, EntityType.OP_MINIONS, true).Process(g, c, s, t, st)),
					Trigger = own < 2 ? RankUp(condemn) : null
				});
			}

			// [BAR_319] Wicked Stab (Rank 1) - Deal $2 damage. (Upgrades when you have 5 Mana.)
			// [BAR_319t] Wicked Stab (Rank 2) - Deal $4 damage. (Upgrades when you have 10 Mana.)
			// [BAR_319t2] Wicked Stab (Rank 3) - Deal $6 damage.
			string[] stab = { "BAR_319", "BAR_319t", "BAR_319t2" };
			for (int rank = 0; rank < stab.Length; rank++)
			{
				int own = rank;
				cards[stab[rank]] = new CardDef(AnyTarget, new Power
				{
					PowerTask = new CustomTask((g, c, s, t, st) =>
						new DamageTask(2 * (RankOf(c, own) + 1), EntityType.TARGET, true).Process(g, c, s, t, st)),
					Trigger = own < 2 ? RankUp(stab) : null
				});
			}

			// [CATA_303] Purifying Breath - Deal $5 damage to a minion. If it dies, restore #5 Health to the enemy hero.
			cards["CATA_303"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(5, EntityType.TARGET, true),
					new ConditionTask(EntityType.TARGET, SelfCondition.IsDead),
					new FlagTask(true, new HealTask(5, EntityType.OP_HERO)))
			});

			// [CATA_723] Drakeadon Mongrel - Deathrattle: Summon two random 4-Cost minions.
			cards["CATA_723"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					ComplexTask.SummonRandomMinion(GameTag.COST, 4),
					ComplexTask.SummonRandomMinion(GameTag.COST, 4))
			});

			// [DED_513] Defias Leper - Battlecry: If you're holding a Shadow spell, deal 2 damage.
			// The target is offered only while a Shadow spell is in hand (replays: no target otherwise).
			cards["DED_513"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 } }, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is ICharacter target && HoldsShadowSpell(c))
						Generic.DamageCharFunc.Invoke((IPlayable)s, target, 2, false);
				})
			})
			{
				TargetingAvailability = (c, card) => HoldsShadowSpell(c)
			};

			// [EDR_060] Ward of Earth - Gain 5 Armor. Summon a random 5-Cost minion and give it Taunt.
			cards["EDR_060"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					new ArmorTask(5).Process(g, c, s, t, st);
					Minion minion = SummonMinion(g, c, s, M63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 5));
					if (minion != null)
						minion.HasTaunt = true;
				})
			});

			// [EDR_233] Spirits of the Forest - Choose One - Summon three 2/3 Wolves with Taunt; or Summon two 4/3 Falcons with Windfury.
			cards["EDR_233"] = new CardDef(new Power());
			cards["EDR_233a"] = new CardDef(new Power { PowerTask = new SummonTask("EX1_tk11", 3) });
			cards["EDR_233b"] = new CardDef(new Power { PowerTask = new SummonTask("EDR_233t2", 2) });
			cards["EDR_233t2"] = new CardDef();

			// [JAIL_312] Contraband Wands - Get 3 Arcane Missiles.
			cards["JAIL_312"] = new CardDef(new Power { PowerTask = new AddCardTo("EX1_277", EntityType.HAND, 3) });

			// [NX2_020] Cannibalize - Destroy a minion. Restore its Health to all friendly characters.
			cards["NX2_020"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion m))
						return;
					int health = m.Health;
					m.Destroy();
					new HealTask(health, EntityType.FRIENDS).Process(g, c, s, t, st);
				})
			});

			// [SW_108] First Flame - Deal $2 damage to a minion. Add a Second Flame to your hand.
			// The base card is the reprint of CORE_SW_108 (DominoEffectSpellsCardsGen, token SW_108t).
			cards["SW_108"] = cards["CORE_SW_108"];

			// [SW_442] Void Shard - Lifesteal. Deal $4 damage.
			cards["SW_442"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = new DamageTask(4, EntityType.TARGET, true)
			});

			// [TIME_611] Timestop - Deal $3 damage. Freeze two random enemy minions.
			cards["TIME_611"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(3, EntityType.TARGET, true),
					new IncludeTask(EntityType.OP_MINIONS),
					new RandomTask(2, EntityType.STACK),
					new SetGameTagTask(GameTag.FROZEN, 1, EntityType.STACK))
			});

			// [TIME_712] Dethrone - Destroy a minion. Combo: Summon a random 8-Cost minion.
			cards["TIME_712"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new DestroyTask(EntityType.TARGET),
				ComboTask = ComplexTask.Create(
					new DestroyTask(EntityType.TARGET),
					ComplexTask.SummonRandomMinion(GameTag.COST, 8))
			});

			// [SW_439] Vibrant Squirrel - Deathrattle: Shuffle 4 Acorns into your deck. When drawn, summon a 2/1 Squirrel.
			// The base card is the reprint of CORE_SW_439 (SearingTotemTriggersCardsGen, tokens SW_439t and SW_439t2).
			cards["SW_439"] = cards["CORE_SW_439"];
		}

		private static bool HoldsShadowSpell(Controller c) =>
			c.HandZone.Any(p => p.Card.Type == CardType.SPELL && p.Card[GameTag.SPELL_SCHOOL] == ShadowSpellSchool);
	}
}
