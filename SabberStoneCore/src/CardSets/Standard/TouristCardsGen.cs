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

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// five Tourists of Island Vacation. Tourist (tag 3228) is a deck-building rule; in play they are
	/// ordinary minions. VAC_957, VAC_519, VAC_336 (a two-step target, a counter of casts, a hero Discover) and VAC_507
	/// (quarantined by AuraRootsPrintSnapshotIdentityTest) are not implemented.
	/// </summary>
	internal static class TouristCardsGen
	{
		/// <summary>SPELL_SCHOOL values Arcane..Fel (TAG_SPELL_SCHOOL of the client; Physical Combat is not a school of a spell).</summary>
		private const int FirstSchool = 1, LastSchool = 7;

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [VAC_501] Aranna, Thrill Seeker - Damage your hero takes on your turn is redirected to a random enemy.
			// Redirected in Character.TakeDamage (TouristMechanics.ArannaRedirect).
			cards["VAC_501"] = new CardDef();

			// [WORK_013] Turbulus - Battlecry: Give +1/+1 to all other Battlecry minions in your hand, deck, and battlefield.
			cards["WORK_013"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> minions = c.HandZone.Cast<IPlayable>().Concat(c.DeckZone).Concat(c.BoardZone)
						.Where(p => p != s && p.Card.Type == CardType.MINION && p.Card[GameTag.BATTLECRY] != 0).ToList();
					Card buff = Cards.FromId("WORK_013e");
					foreach (IPlayable minion in minions)
						Generic.AddEnchantmentBlock(g, buff, (IPlayable)s, minion);
				})
			});
			cards["WORK_013e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [VAC_413] Ranger Gilly - At the end of your turn, get a 2/3 Crocolisk. Deathrattle: Give all minions in your hand +2/+3.
			cards["VAC_413"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = new AddCardTo("VAC_413t", EntityType.HAND) },
				DeathrattleTask = ComplexTask.Create(
					new IncludeTask(EntityType.HAND),
					new FilterStackTask(new SelfCondition(me => me.Card.Type == CardType.MINION)),
					new AddEnchantmentTask("VAC_413e3", EntityType.STACK))
			});
			cards["VAC_413t"] = new CardDef();
			cards["VAC_413e3"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3))
			});

			// [VAC_340] Hamm, the Hungry - Taunt. At the end of your turn, eat a minion in the enemy's deck to gain +2/+2.
			// Replays don't show whether the minion is chosen at random (a random one is taken); with none, nothing happens.
			cards["VAC_340"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Controller enemy = c.Opponent;
						List<IPlayable> food = enemy.DeckZone.Where(p => p.Card.Type == CardType.MINION).ToList();
						if (food.Count == 0) return;
						g.OnRandomHappened(true);
						IPlayable eaten = food[g.Random.Next(food.Count)];
						enemy.GraveyardZone.Add(enemy.DeckZone.Remove(eaten));
						Generic.AddEnchantmentBlock(g, Cards.FromId("VAC_340e"), (IPlayable)s, s);
					})
				}
			});
			cards["VAC_340e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [VAC_437] Buttons - Battlecry: Draw a spell of each spell school (Arcane, Fire, Frost, Nature, Holy, Shadow, Fel).
			cards["VAC_437"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(Enumerable.Range(FirstSchool, LastSchool - FirstSchool + 1)
					.Select(school => ComplexTask.DrawFromDeck(1, SelfCondition.IsSpell,
						TheUnseenAtlasDrawCardsGen.IsSpellSchool(school))).ToArray())
			});
		}
	}
}
