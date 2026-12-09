// SPDX-License-Identifier: AGPL-3.0-or-later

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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Hard queue, family E: random card generation. Rules from the card text and replays.
	/// </summary>
	internal static class MelomaniaCardsGen
	{
		private const int Fire = 2;   // SPELL_SCHOOL value (SpellSchoolMetadata)

		// Headmaster Kel'Thuzad: graveyard sizes when the Spellburst spell was cast, and the armed flag.
		private const GameTag GraveFriendly = (GameTag)103010;
		private const GameTag GraveEnemy = (GameTag)103011;
		private const GameTag Armed = (GameTag)103012;

		private static bool IsFireSpell(Card p) => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == Fire;

		private static IPlayable AddGenerated(Controller c, IEntity source, Card card)
		{
			if (card == null || c.HandZone.IsFull)
				return null;
			IPlayable entity = Entity.FromCard(c, card);
			entity[GameTag.DISPLAYED_CREATOR] = source.Id;
			Generic.AddHandPhase.Invoke(c, entity);
			return entity;
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [ETC_367] Melomania - Each time you play a minion this turn, add a random Shaman spell to your hand.
			cards["ETC_367"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("ETC_367e", EntityType.CONTROLLER)
			});
			cards["ETC_367e"] = new CardDef(new Power
			{
				Enchant = new Enchant { IsOneTurnEffect = true },
				Trigger = new Trigger(TriggerType.PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
						M63.AddToHand(c, s, M63.RandomCard(g, p => p.Type == CardType.SPELL && Cards.IsClassCard(p, CardClass.SHAMAN))))
				}
			});

			// [ETC_540] Pyrotechnician - After you cast a spell, add a random Fire spell to your hand (any class).
			cards["ETC_540"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) => M63.AddToHand(c, s, M63.RandomCard(g, IsFireSpell)))
				}
			});

			// [GDB_301] Supernova - Fill your hand with random Fire spells. They cost (1).
			cards["GDB_301"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					while (!c.HandZone.IsFull)
					{
						IPlayable added = AddGenerated(c, s, M63.RandomCard(g, IsFireSpell));
						if (added == null)
							break;
						Effects.SetCost(1).ApplyTo(added);
					}
				})
			});

			// [GDB_303] Blasteroid - Battlecry: Shuffle 5 random Fire spells into your deck. They cost (2) less.
			cards["GDB_303"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 5 && !c.DeckZone.IsFull; i++)
					{
						Card card = M63.RandomCard(g, IsFireSpell);
						if (card == null)
							break;
						IPlayable shuffled = Entity.FromCard(c, card, new EntityData { { GameTag.DISPLAYED_CREATOR, s.Id } });
						if (Generic.ShuffleIntoDeck.Invoke(c, null, shuffled))
							Effects.ReduceCost(2).ApplyTo(shuffled);
					}
				})
			});

			// [SCH_234] Shifty Sophomore - Stealth. Spellburst: Add a Combo card to your hand.
			cards["SCH_234"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.CAST_SPELL)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					RemoveAfterTriggered = true,
					SingleTask = ComplexTask.Create(
						new CustomTask((g, c, s, t, st) => M63.AddToHand(c, s, M63.RandomCard(g, p => p[GameTag.COMBO] > 0))),
						new SetGameTagTask(GameTag.SPELLBURST, 0, EntityType.SOURCE))
				}
			});

			// [SCH_224] Headmaster Kel'Thuzad - Spellburst: If the spell destroys any minions, summon them.
			// The cast records both graveyards; after the spell, the minions that entered them are summoned again
			// (friendly first, then enemy, each in death order).
			cards["SCH_224"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.CAST_SPELL)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						// Runs at once: the graveyards must be read before the spell resolves.
						FastExecution = true,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							if (s[GameTag.SPELLBURST] <= 0)
								return;
							s[GraveFriendly] = c.GraveyardZone.Count;
							s[GraveEnemy] = c.Opponent.GraveyardZone.Count;
							s[Armed] = 1;
							s[GameTag.SPELLBURST] = 0;
						})
					},
					new Trigger(TriggerType.AFTER_CAST)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							if (s[Armed] == 0)
								return;
							s[Armed] = 0;
							Card[] destroyed = c.GraveyardZone.Skip(s[GraveFriendly])
								.Concat(c.Opponent.GraveyardZone.Skip(s[GraveEnemy]))
								.OfType<Minion>().Select(m => m.Card).ToArray();
							foreach (Card card in destroyed)
								M85.Summon(g, c, s, card);
						})
					})
			});
		}
	}
}
