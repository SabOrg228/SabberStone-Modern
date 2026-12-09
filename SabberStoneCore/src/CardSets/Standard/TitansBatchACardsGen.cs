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

namespace SabberStoneCore.CardSets.Standard
{
	internal static class TitansBatchACardsGen
	{
		private const GameTag ChooseBothPending = (GameTag)92702;
		private const GameTag ChooseBothLocationTurn = (GameTag)92802;
		private const GameTag TarSlickTurn = (GameTag)92710;
		private const GameTag TarSlickCount = (GameTag)92711;

		private static readonly Dictionary<PlayReq, int> FriendlyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> AnyCharacterTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static readonly string[] VortexIds =
		{
			"TTN_480t", "TTN_480t1", "TTN_480t2", "TTN_480t3",
			"TTN_480t4", "TTN_480t5", "TTN_480t6", "TTN_480t7"
		};

		internal static void GrantChooseBothThisTurn(Controller controller) =>
			controller[ChooseBothLocationTurn] = controller.Game.Turn;

		internal static bool IsChooseBothPending(Controller controller, bool includeLocation = true) =>
			controller != null && (controller[ChooseBothPending] > 0 ||
				includeLocation && controller[ChooseBothLocationTurn] > 0 &&
				controller[ChooseBothLocationTurn] == controller.Game.Turn);

		internal static bool ConsumeChooseBoth(Controller controller, bool includeLocation = true)
		{
			if (!IsChooseBothPending(controller, includeLocation))
				return false;
			controller[ChooseBothPending] = 0;
			if (includeLocation)
				controller[ChooseBothLocationTurn] = 0;
			return true;
		}

		internal static int MinionDamageDoublings(ICharacter target)
		{
			if (!(target is Minion) || target.Game?.CurrentPlayer == null)
				return 0;

			Controller current = target.Game.CurrentPlayer;
			return current[TarSlickTurn] == target.Game.Turn ? current[TarSlickCount] : 0;
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["TTN_083"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 4; i++)
						Generic.ShuffleIntoDeck.Invoke(c, s, Entity.FromCard(c, Cards.FromId("TTN_083t")));
				})
			});
			cards["TTN_083t"] = new CardDef(new Power
			{
				TopdeckTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion giant) || giant.Zone != c.HandZone || c.BoardZone.IsFull)
						return;
					c.HandZone.Remove(giant);
					Generic.SummonBlock.Invoke(g, giant, -1, s);
					Generic.Draw(c);
				})
			});

			cards["TTN_088"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.RevealedSecretCards.Count)
			});

			cards["TTN_441"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion source) || source.Zone != c.BoardZone)
						return;
					IPlayable[] choices = c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToArray();
					if (choices.Length == 0)
						return;
					g.OnRandomHappened(choices.Length > 1);
					IPlayable transformed = Generic.ChangeEntityBlock(c, source,
						choices[g.Random.Next(choices.Length)].Card, true);
					if (transformed is Minion copy && copy.Zone == c.BoardZone)
					{
						Generic.AddEnchantmentBlock(g, Cards.FromId("TTN_441e2"), (IPlayable)s, copy);
						copy.AttackDamage = 8;
						copy.BaseHealth = 8;
						copy.Damage = 0;
					}
				})
			});
			cards["TTN_441e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetAttack(8), Effects.SetMaxHealth(8))
			});

			cards["TTN_480"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int schools = c[LightOfTheNewMoonCardsGen.SpellSchoolsCast];
					int count = 0;
					while (schools != 0)
					{
						schools &= schools - 1;
						count++;
					}
					for (int i = 0; i < count && !c.BoardZone.IsFull; i++)
					{
						g.OnRandomHappened(true);
						string id = VortexIds[g.Random.Next(VortexIds.Length)];
						var vortex = (Minion)Entity.FromCard(c, Cards.FromId(id), creator: s);
						Generic.SummonBlock.Invoke(g, vortex, -1, s);
					}
				})
			});
			foreach (string id in VortexIds)
				cards[id] = new CardDef();

			cards["TTN_482"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.DeckZone.IsFull || !(s is Minion dead))
						return;
					var copy = (Minion)Entity.FromCard(c, dead.Card);
					copy.AttackDamage = dead.AttackDamage + 3;
					copy.BaseHealth = dead.BaseHealth + 3;
					Generic.ShuffleIntoDeck.Invoke(c, s, copy);
				})
			});

			cards["TTN_486"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = new AddEnchantmentTask("TTN_486e", EntityType.TARGET)
			});
			cards["TTN_486e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(3)),
				Trigger = new Trigger(TriggerType.TURN_START) { SingleTask = RemoveEnchantmentTask.Task }
			});

			cards["TTN_487"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					EmeraldDreamMechanics.DiscoverFromDeck(g, c, s,
						p => p.Card.Type == CardType.MINION,
						(g2, c2, source, drawn) => SummonTentacle(g2, c2, source, drawn)))
			});
			cards["TTN_487t"] = new CardDef();

			cards["TTN_503"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => c[ChooseBothPending] = 1)
			});
			cards["TTN_503e"] = new CardDef();

			cards["TTN_716"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
					{
						Card mech = GoldwingMinionsCardsGen.RandomCard(g,
							p => p.Type == CardType.MINION && p.IsRace(Race.MECHANICAL) && p.Modular);
						int handCount = c.HandZone.Count;
						GoldwingMinionsCardsGen.AddToHand(c, s, mech);
						IPlayable added = c.HandZone.Count > handCount ? c.HandZone.LastOrDefault() : null;
						if (added != null)
							Generic.AddEnchantmentBlock(g, Cards.FromId("TTN_716e"), (IPlayable)s, added);
					}
				})
			});
			cards["TTN_716e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.ReduceCost(2))
			});

			cards["TTN_723"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Generic.AddEnchantmentBlock(g, Cards.FromId("TTN_723e"), (IPlayable)s, c);
					StrangeEnergyMinionsCardsGen.DrawWhere(g, c,
						p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.MECHANICAL));
				})
			});
			cards["TTN_723e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
				{
					Condition = new SelfCondition(p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.MECHANICAL)),
					RemoveTrigger = (TriggerType.PLAY_CARD,
						new SelfCondition(p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.MECHANICAL)))
				}
			});
			cards["TTN_723e1"] = new CardDef();

			cards["TTN_726"] = new CardDef(AnyCharacterTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Controller current = g.CurrentPlayer;
					if (current[TarSlickTurn] != g.Turn)
					{
						current[TarSlickTurn] = g.Turn;
						current[TarSlickCount] = 0;
					}
					current[TarSlickCount]++;
					Generic.AddEnchantmentBlock(g, Cards.FromId("TTN_726e"), (IPlayable)s, current);
					new DamageTask(1, EntityType.TARGET, true).Process(g, c, s, t, st);
				})
			});
			cards["TTN_726e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END) { SingleTask = RemoveEnchantmentTask.Task }
			});

			cards["TTN_728"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					EmeraldDreamMechanics.DiscoverFromDeck(g, c, s,
						p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.MECHANICAL),
						(g2, c2, source, drawn) =>
						{
							if (drawn.Zone is HandZone)
								Generic.AddEnchantmentBlock(g2, Cards.FromId("TTN_728e1"),
									(IPlayable)source, drawn);
						}))
			});
			cards["TTN_728e1"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1))
			});
		}

		private static void SummonTentacle(Game game, Controller controller, IEntity source, IPlayable drawn)
		{
			if (!(drawn is Minion chosen) || controller.BoardZone.IsFull)
				return;
			var tentacle = (Minion)Entity.FromCard(controller, Cards.FromId("TTN_487t"), creator: source);
			tentacle.AttackDamage = chosen.AttackDamage;
			tentacle.BaseHealth = chosen.BaseHealth;
			Generic.SummonBlock.Invoke(game, tentacle, -1, source);
		}
	}
}
