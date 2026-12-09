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

namespace SabberStoneCore.CardSets.Standard
{
	internal static class OutlandACardsGen
	{
		private static readonly Dictionary<PlayReq, int> EnemyMinionTarget = new Dictionary<PlayReq, int>
		{
			[PlayReq.REQ_TARGET_TO_PLAY] = 0,
			[PlayReq.REQ_MINION_TARGET] = 0,
			[PlayReq.REQ_ENEMY_TARGET] = 0
		};

		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			[PlayReq.REQ_TARGET_TO_PLAY] = 0,
			[PlayReq.REQ_MINION_TARGET] = 0
		};

		private static readonly Dictionary<PlayReq, int> AnyCharacterTarget = new Dictionary<PlayReq, int>
		{
			[PlayReq.REQ_TARGET_TO_PLAY] = 0
		};

		private static readonly CardClass[] SecretClasses =
		{
			CardClass.DEATHKNIGHT, CardClass.DRUID, CardClass.HUNTER, CardClass.MAGE, CardClass.PALADIN,
			CardClass.PRIEST, CardClass.ROGUE, CardClass.SHAMAN, CardClass.WARLOCK, CardClass.WARRIOR,
			CardClass.DEMONHUNTER
		};

		private static Card[] HanarSecretChoices(Game game, Card playedSecret)
		{
			Card[] secrets = Cards.FormatTypeCards(game.FormatType)
				.Where(card => card.Type == CardType.SPELL && card.IsSecret && Cards.CanGenerate(card))
				.Distinct()
				.ToArray();
			var classCandidates = new List<Card>();

			foreach (CardClass cardClass in SecretClasses)
			{
				if (Cards.IsClassCard(playedSecret, cardClass))
					continue;

				Card[] classSecrets = secrets.Where(card => Cards.IsClassCard(card, cardClass)).ToArray();
				if (classSecrets.Length > 0)
					classCandidates.Add(M74.RandomOf(game, classSecrets));
			}

			Card[] uniqueCandidates = classCandidates.Distinct().ToArray();
			int numberOfChoices = Math.Min(3, uniqueCandidates.Length);
			if (numberOfChoices == 0)
				return new Card[0];
			if (uniqueCandidates.Length > numberOfChoices)
				game.OnRandomHappened(true);
			return DiscoverTask.GetChoices(new[] { uniqueCandidates }, numberOfChoices, game.Random);
		}

		private static Minion SummonClefthoof(Game g, Controller c, IEntity source)
		{
			if (c.BoardZone.IsFull)
				return null;

			var clefthoof = (Minion)Entity.FromCard(c, Cards.FromId("BT_163t"), new EntityData
			{
				{ GameTag.ZONE, (int)Zone.PLAY },
				{ GameTag.DISPLAYED_CREATOR, source.Id }
			});
			Generic.SummonBlock.Invoke(g, clefthoof, -1, source);
			return clefthoof.Zone == c.BoardZone && !clefthoof.ToBeDestroyed ? clefthoof : null;
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// Both Warmaul Challenger printings share the same optional-target battle logic.
			cards["BT_120"] = UnknownVoyagerCardsGen.WarmaulChallenger();

			// Marsh Hydra adds a random collectible minion from the full format pool after it attacks.
			cards["BT_133"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
						M63.AddToHand(c, s, M63.RandomCard(g,
							card => card.Type == CardType.MINION && card.Cost == 8)))
				}
			});

			// Glowfly Swarm counts the other spells still in hand and summons one native Glowfly for each.
			cards["BT_135"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int spells = c.HandZone.Count(card => card != s && card.Card.Type == CardType.SPELL);
					for (int i = 0; i < spells && !c.BoardZone.IsFull; i++)
						M63.Summon(g, c, s, Cards.FromId("BT_135t"));
				})
			});

			// Bloodboil Brute costs one less for every damaged minion on either board.
			cards["BT_138"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.BoardZone.Concat(p.Controller.Opponent.BoardZone)
					.Count(minion => minion.Card.Type == CardType.MINION && minion.Damage > 0))
			});

			// Nagrand Slam summons up to four Clefthoofs and has each attack a random enemy.
			cards["BT_163"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 4; i++)
					{
						Minion clefthoof = SummonClefthoof(g, c, s);
						if (clefthoof == null)
							break;

						ICharacter[] enemies = M74.Row(c.Opponent)
							.Where(minion => !minion.ToBeDestroyed && !minion.Untouchable)
							.Cast<ICharacter>()
							.Concat(new ICharacter[] { c.Opponent.Hero })
							.ToArray();
						ICharacter target = M74.RandomOf(g, enemies);
						if (target == null)
							continue;

						new AttackTask(EntityType.SOURCE, EntityType.TARGET).Process(g, c, clefthoof, target, st);
						g.DeathProcessingAndAuraUpdate();
					}
				})
			});

			// Hanar discovers a Secret from a class other than the friendly Secret just played.
			cards["BT_188"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = SelfCondition.IsSecret,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t?.Card == null)
							return;
						Card[] choices = HanarSecretChoices(g, t.Card);
						if (choices.Length > 0)
							Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL,
								ChoiceAction.HAND, choices, null);
					})
				}
			});

			// Replicat-o-tron replaces one random neighbor with a copy carrying this minion's board enchantments.
			cards["BT_190"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var replicatron = (Minion)s;
						if (replicatron.Zone != c.BoardZone || replicatron.ToBeDestroyed)
							return;
						Minion neighbor = M74.RandomOf(g, replicatron.GetAdjacentMinions());
						if (neighbor != null)
						{
							Minion copy = (Minion)Generic.Copy(c, replicatron, replicatron, Zone.PLAY,
								summon: false, copyNativeTags: true);
							c.BoardZone.Replace(neighbor, copy);
							if (ReferenceEquals(g.CurrentEventData?.EventSource, neighbor))
								g.CurrentEventData.EventSource = copy;
						}
					})
				}
			});

			// Unstable Felbolt damages the chosen enemy minion and a random living friendly minion.
			cards["BT_199"] = new CardDef(EnemyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					new DamageTask(3, EntityType.TARGET, true).Process(g, c, s, t, st);
					Minion friendly = M74.RandomOf(g, M74.Row(c)
						.Where(minion => !minion.ToBeDestroyed && !minion.Untouchable).ToList());
					if (friendly != null)
						new DamageTask(3, EntityType.TARGET, true).Process(g, c, s, friendly, st);
				})
			});

			// Scrap Shot damages its selected character and buffs a random Beast other than itself in hand.
			cards["BT_205"] = new CardDef(AnyCharacterTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(3, EntityType.TARGET, true),
					new CustomTask((g, c, s, t, st) =>
					{
						IPlayable beast = M74.RandomOf(g, c.HandZone
							.Where(card => card != s && card.Card.Type == CardType.MINION && card.Card.IsRace(Race.BEAST))
							.ToList());
						if (beast != null)
							M74.Enchant(g, s, beast, "BT_205e");
					})),
			});

			// Scavenger's Ingenuity draws a Beast and buffs that drawn entity.
			cards["BT_213"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = M74.DrawWhere(g, c, card => M74.IsMinionOf(card, Race.BEAST));
					if (drawn is Minion && drawn.Zone == c.HandZone)
						M74.Enchant(g, s, drawn, "BT_213e");
				})
			});
			cards["BT_213e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) });

			// Dragonmaw Overseer gives one other friendly minion +2/+2 at the end of its controller's turn.
			cards["BT_256"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Minion other = M74.RandomOf(g, M74.Row(c)
							.Where(minion => minion != s && !minion.ToBeDestroyed && !minion.Untouchable).ToList());
						if (other != null)
							M74.Enchant(g, s, other, "BT_256e");
					})
				}
			});
			cards["BT_256e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(2))
			});

			// Apotheosis buffs any minion with +2/+3 and Lifesteal.
			cards["BT_257"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new AddEnchantmentTask("BT_257e", EntityType.TARGET)
			});
			cards["BT_257e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3), Effects.Lifesteal)
			});

			// Dragonmaw Sentinel gains +1 Attack and Lifesteal while its Battlecry finds a Dragon in hand.
			cards["BT_262"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (M63.Holding(c, Race.DRAGON))
						M74.Enchant(g, s, s, "BT_262e");
				})
			});
			cards["BT_262e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), Effects.Lifesteal)
			});

			cards["BT_205e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(3), Effects.Health_N(3))
			});
		}
	}
}
