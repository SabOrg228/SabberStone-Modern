// SPDX-License-Identifier: AGPL-3.0-or-later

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
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M68 = SabberStoneCore.CardSets.Standard.DeckMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Imp-formants and the Follow the X package.</summary>
	internal static class ImpCardsGen
	{
		private const string Imp = "CAP_400t2t";

		private static void PutImpFormant(Game g, Controller c, IEntity source, int amount)
		{
			for (int i = 0; i < amount; i++)
			{
				if (c.Opponent.DeckZone.IsFull)
					return;
				var token = (IPlayable)Entity.FromCard(c.Opponent, Cards.FromId(Imp));
				token[M85.ImpOwner] = c.PlayerId;
				Generic.ShuffleIntoDeck.Invoke(c.Opponent, (IPlayable)source, token);
			}
		}

		private static void FollowEffect(Game g, Controller c, IEntity source, string effect)
		{
			switch (effect)
			{
				case "CAP_002e":
				{
					Card[] offers = M64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p[GameTag.STEALTH] > 0);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 is IPlayable picked)
								Generic.AddEnchantmentBlock(g2, Cards.FromId("CAP_002e"), (IPlayable)s2, c2, picked.Id);
						}));
					break;
				}
				case "CAP_402e":
					PutImpFormant(g, c, source, 1);
					ApplyToRandomHandCard(g, c, source, "CAP_402e");
					break;
				case "CAP_802e1":
					M85.Summon(g, c, source, Cards.FromId("CAP_802t"));
					ApplyToRandomHandCard(g, c, source, "CAP_802e1");
					break;
			}
		}

		private static void ApplyToRandomHandCard(Game g, Controller c, IEntity source, string enchantment)
		{
			IPlayable pick = M74.RandomOf(g, c.HandZone.ToArray());
			if (pick != null)
				Generic.AddEnchantmentBlock(g, Cards.FromId(enchantment), (IPlayable)source, c, pick.Id);
		}

		private static CardDef FollowCard(string enchantment) => new CardDef(new Power
		{
			Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
			{
				TriggerSource = TriggerSource.FRIENDLY,
				SingleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Enchantment e) || !(t is IPlayable played) || played.Id != e.ScriptTag1)
						return;
					e.Remove();
					FollowEffect(g, c, played, enchantment);
				})
			}
		});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [CAP_400] Kabal Conspirator - Deathrattle: Put two 3/3 Imp-formants into the enemy deck. They summon for YOU when drawn.
			cards["CAP_400"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) => PutImpFormant(g, c, s, 2))
			});
			cards[Imp] = new CardDef(new Power
			{
				TopdeckTask = new CustomTask((g, c, s, t, st) =>
				{
					int owner = ((IPlayable)s)[M85.ImpOwner];
					Controller summoner = owner == 2 ? g.Player2 : g.Player1;
					M85.Summon(g, summoner, s, Cards.FromId(Imp));
				})
			});

			// [CAP_404] Harsh Sentence - Enemy minions cost (2) more next turn. Put two 3/3 Imp-formants into the enemy deck.
			cards["CAP_404"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					PutImpFormant(g, c, s, 2);
					Generic.AddEnchantmentBlock(g, Cards.FromId("CAP_404e"), (IPlayable)s, c);
				})
			});
			cards["CAP_404e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.OP_HAND, Effects.AddCost(2))
				{
					Condition = SelfCondition.IsMinion
				},
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = true,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (g.CurrentPlayer == c.Opponent)
							((Enchantment)s).Remove();
					})
				}
			});

			// [CAP_401] Corrupt Constable - Battlecry: If the enemy deck has any Imp-formants, move one to the top and give it +2/+2.
			cards["CAP_401"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable imp = c.Opponent.DeckZone.FirstOrDefault(p => p.Card.Id == Imp);
					if (imp == null)
						return;
					M68.PutOnTop(c.Opponent, imp);
					Generic.AddEnchantmentBlock(g, Cards.FromId("CAP_401e"), (IPlayable)s, imp);
				})
			});
			cards["CAP_401e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [CAP_402] Follow the Evidence - Put a 3/3 Imp-formant into the enemy deck. Give a playable card in your hand this effect for a turn.
			cards["CAP_402"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					PutImpFormant(g, c, s, 1);
					ApplyToRandomHandCard(g, c, s, "CAP_402e");
				})
			});
			cards["CAP_402e"] = FollowCard("CAP_402e");

			// [CAP_403] Frame Job - Destroy two random enemy minions. Discover a minion in the enemy deck to put on top.
			cards["CAP_403"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
						M74.RandomOf(g, M85.EnemyMinions(c))?.Destroy();
					IPlayable[] options = c.Opponent.DeckZone.Where(p => p.Card.Type == CardType.MINION)
						.GroupBy(p => p.Card.Id).Select(grp => grp.First()).Take(3).ToArray();
					if (options.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK,
						options.Select(p => p.Card).ToArray(), new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (!(t2 is IPlayable picked))
								return;
							IPlayable original = c2.Opponent.DeckZone.FirstOrDefault(p => p.Card.Id == picked.Card.Id);
							if (original != null)
								M68.PutOnTop(c2.Opponent, original);
						}));
				})
			});

			// [CAP_002] Follow the Footsteps - Discover a Stealth minion. Give it this effect for a turn.
			cards["CAP_002"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => FollowEffect(g, c, s, "CAP_002e"))
			});
			cards["CAP_002e"] = FollowCard("CAP_002e");

			// [CAP_802] Follow the Ghosts - Summon a 2/1 Ghost with Reborn. Give a playable card in your hand this effect for a turn.
			cards["CAP_802"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					M85.Summon(g, c, s, Cards.FromId("CAP_802t"));
					ApplyToRandomHandCard(g, c, s, "CAP_802e1");
				})
			});
			cards["CAP_802e1"] = FollowCard("CAP_802e1");
		}
	}
}
