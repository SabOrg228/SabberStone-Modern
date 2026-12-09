// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class GolemCardsGen
	{
		private static readonly string[] Sizes = { "BAR_079_m1", "BAR_079_m2", "BAR_079_m3" };
		private static readonly (string Id, GameTag Tag)[] Keywords =
		{
			("BAR_079t4", GameTag.RUSH), ("BAR_079t5", GameTag.TAUNT), ("BAR_079t6", GameTag.DIVINE_SHIELD),
			("BAR_079t7", GameTag.LIFESTEAL), ("BAR_079t8", GameTag.STEALTH), ("BAR_079t9", GameTag.POISONOUS)
		};
		private static readonly string[][] EffectIds =
		{
			new[] { "BAR_079t10", "BAR_079t11", "BAR_079t12", "BAR_079t13", "BAR_079t14", "BAR_079t15" },
			new[] { "BAR_079t10b", "BAR_079t11", "BAR_079t12b", "BAR_079t13b", "BAR_079t14b", "BAR_079t15b" },
			new[] { "BAR_079t10c", "BAR_079t11", "BAR_079t12c", "BAR_079t13c", "BAR_079t14c", "BAR_079t15c" }
		};
		private static readonly string[] WildvineBuffs = { "BAR_079t10e", "BAR_079t10be", "BAR_079t10ce" };

		private static Card Herb(string id)
		{
			if (id != "BAR_079t10c")
				return Cards.FromId(id);

			// Reuse Wildvine's choice art for the Superior text.
			Card wildvine = Cards.FromId("BAR_079t10b");
			Card option = wildvine.WithIdentity(id, wildvine.AssetId);
			option.Text = "<b>Battlecry:</b> Give your other minions +4/+4.";
			return option;
		}

		private static Card[] Three(Game game, IEnumerable<Card> pool)
		{
			game.OnRandomHappened(true);
			return DiscoverTask.GetChoices(new[] { pool.ToArray() }, 3, game.Random);
		}

		private static void FollowUp(Controller controller, IEntity source, Card[] options, ISimpleTask next)
		{
			// Finish the current golem before the next Battlecry starts its own chain.
			Choice waiting = controller.Choice.NextChoice;
			controller.Choice.NextChoice = null;
			Generic.CreateChoiceCards(controller, source, null, ChoiceType.GENERAL, ChoiceAction.KEEP, options, next);
			controller.Choice.NextChoice.NextChoice = waiting;
		}

		private static void AffectEnemies(Game game, Controller controller, IPlayable source, int rank, bool freeze)
		{
			var targets = controller.Opponent.BoardZone.Where(m =>
				m.Card.Type == CardType.MINION && !m.Untouchable && !m.ToBeDestroyed).ToList();
			if (rank < 2)
			{
				var selected = new List<Minion>();
				while (selected.Count <= rank && targets.Count > 0)
				{
					Minion pick = StrangeEnergyMinionsCardsGen.RandomOf(game, targets);
					targets.Remove(pick);
					selected.Add(pick);
				}
				targets = selected;
			}

			foreach (Minion target in targets)
				if (freeze)
					target.IsFrozen = true;
				else
					Generic.DamageCharFunc(source, target, 3, false);
		}

		private static ISimpleTask Battlecry(int rank, int effect)
		{
			switch (effect)
			{
				case 0:
					return new CustomTask((g, c, s, t, st) =>
					{
						foreach (Minion minion in c.BoardZone.Where(m =>
							m != s && m.Card.Type == CardType.MINION && !m.Untouchable).ToArray())
							StrangeEnergyMinionsCardsGen.Enchant(g, s, minion, WildvineBuffs[rank]);
					});
				case 1: return new SummonCopyTask(EntityType.SOURCE);
				case 2: return new CustomTask((g, c, s, t, st) => AffectEnemies(g, c, (IPlayable)s, rank, true));
				case 3: return new CustomTask((g, c, s, t, st) => AffectEnemies(g, c, (IPlayable)s, rank, false));
				case 5: return new DrawTask(1 << rank);
				default: return null;
			}
		}

		private static void GiveGolem(Controller controller, IEntity source, Card form, Card keyword, Card ingredient)
		{
			int rank = Array.IndexOf(Sizes, form.Id);
			int effect = Array.IndexOf(EffectIds[rank], ingredient.Id);
			ISimpleTask task = Battlecry(rank, effect);
			var tags = form.Tags.Select(tag => new Tag(tag.Key, tag.Value)).ToList();
			tags.Add(new Tag(GameTag.CARDNAME, form.Name));
			tags.Add(new Tag(GameTag.CARDTEXT, keyword.Text + "\n" + ingredient.Text));
			tags.Add(new Tag(Keywords.Single(k => k.Id == keyword.Id).Tag, 1));
			if (task != null)
				tags.Add(new Tag(GameTag.BATTLECRY, 1));
			else
				tags.Add(new Tag(GameTag.SPELLPOWER, 1 << rank));

			var golem = new Card(form.Id + "/" + keyword.Id + "/" + ingredient.Id, form.AssetId, tags.ToArray(),
				new Dictionary<PlayReq, int>(), Array.Empty<string>(), Array.Empty<Tag>())
			{
				Implemented = true,
				Power = new Power { InfoCardId = form.Id, PowerTask = task }
			};
			// Resurrect/copy effects resolve a card by id, so the composite golem must be reachable.
			controller.Game.RegisterGeneratedCardId(golem);
			GoldwingMinionsCardsGen.AddToHand(controller, source, golem);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["BAR_079"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.DeckZone.Any(p => p.Cost == 4))
						return;
					Generic.CreateChoiceCards(c, s, null, ChoiceType.GENERAL, ChoiceAction.KEEP,
						Sizes.Select(Cards.FromId).ToArray(), new CustomTask((g2, c2, s2, size, st2) =>
						{
							Card form = size.Card;
							FollowUp(c2, s2, Three(g2, Keywords.Select(k => Cards.FromId(k.Id))),
								new CustomTask((g3, c3, s3, first, st3) =>
								{
									Card keyword = first.Card;
									Card[] effects = Three(g3, EffectIds[Array.IndexOf(Sizes, form.Id)].Select(Herb));
									FollowUp(c3, s3, effects, new CustomTask((g4, c4, s4, second, st4) =>
										GiveGolem(c4, s4, form, keyword, second.Card)));
								}));
						}));
				})
			});
			for (int rank = 0; rank < WildvineBuffs.Length; rank++)
				cards[WildvineBuffs[rank]] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1 << rank)) });
		}
	}
}
