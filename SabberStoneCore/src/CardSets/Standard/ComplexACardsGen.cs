// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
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
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class ComplexACardsGen
	{
		private const int FrostSchool = 3;
		internal const GameTag FrostSpellsCast = (GameTag)90730;

		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 }
		};

		internal static void RecordFrostSpell(Controller controller, Spell spell)
		{
			if (spell?.Card != null && spell.Card[GameTag.SPELL_SCHOOL] == FrostSchool)
				controller[FrostSpellsCast]++;
		}

		private static void SetManaToZero(Controller controller)
		{
			controller.BaseMana = 0;
			controller.UsedMana = 0;
			controller.TemporaryMana = 0;
			controller.OverloadLocked = 0;
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["AV_107"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c, card => card.Type == CardType.MINION && card.Cost == 8);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 is Minion summoned && summoned.Zone is BoardZone)
								summoned.IsFrozen = true;
						}));
				})
			});

			cards["AV_257"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int frostSpells = c[FrostSpellsCast];
					for (int i = 0; i < frostSpells && !c.BoardZone.IsFull; i++)
						M63.Summon(g, c, s, Cards.FromId("AV_257t"));
				})
			});

			// Character.TakeDamage applies the native Freeze keyword from AV_257t's metadata.
			cards["AV_257t"] = new CardDef();

			cards["AV_292"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("AV_292e", EntityType.TARGET),
					new CustomTask((g, c, s, t, st) =>
					{
						foreach (Minion beast in c.BoardZone.GetAll().Where(minion => minion.IsRace(Race.BEAST)))
							Generic.AddEnchantmentBlock(g, Cards.FromId("AV_292e2"), (IPlayable)s, beast);
					}))
			});
			cards["AV_292e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });
			cards["AV_292e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			cards["AV_333"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c, card => card.IsRace(Race.BEAST),
						anyClass: true, pool: c.MinionCardsThatDied);
					if (offers.Length > 0)
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers, null);
				})
			});

			cards["BAR_030"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card Pick(Func<Card, bool> category) => M63.RandomCard(g, card =>
						card.Implemented && card.Name != s.Card.Name && Cards.IsClassOrNeutral(card, c.HeroClass) &&
						category(card));
					Card[] offers = new[]
					{
						Pick(card => card.Type == CardType.MINION && card.IsRace(Race.BEAST)),
						Pick(card => card.IsSecret),
						Pick(card => card.Type == CardType.WEAPON)
					}.Where(card => card != null).ToArray();
					if (offers.Length > 0)
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers, null);
				})
			});

			cards["BAR_539"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					SetManaToZero(c);
					foreach (IPlayable card in c.HandZone.Concat(c.DeckZone).ToArray())
						Generic.AddEnchantmentBlock(g, Cards.FromId("BAR_539e"), (IPlayable)s, card);
				})
			});
			cards["BAR_539e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) });

			cards["BT_114"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!c.SpellCastPreviousOwnTurn)
						return;
					foreach (Minion minion in c.BoardZone.GetAll().Concat(c.Opponent.BoardZone.GetAll())
						.Where(minion => minion != s && minion.Card.Type == CardType.MINION).ToArray())
						Generic.DamageCharFunc.Invoke((IPlayable)s, minion, 2, false);
				})
			});

			cards["BT_292"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("BT_292e", EntityType.TARGET),
					new DrawTask())
			});
			cards["BT_292e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) });

			cards["BT_301"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.HandZone.IsEmpty)
						return;
					int highestCost = c.HandZone.Max(card => card.Cost);
					IPlayable[] highest = c.HandZone.Where(card => card.Cost == highestCost).ToArray();
					g.OnRandomHappened(highest.Length > 1);
					Generic.DiscardBlock.Invoke(c, highest[g.Random.Next(highest.Length)]);
				})
			});

			cards["BT_341"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
						M63.AddToHand(c, s, M63.RandomCard(g, card => card.Type == CardType.MINION && card.IsRace(Race.DRAGON)))
					)
				}
			});
		}
	}
}
