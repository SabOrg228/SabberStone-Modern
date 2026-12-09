// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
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
	/// Scholomance cards from the coverage queue ranks 66-88.
	/// Transfer Student is intentionally absent: the engine has no game-board identity
	/// from which its board-dependent form can be selected.
	/// </summary>
	internal static class ScholoCardsGen
	{
		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static readonly Dictionary<PlayReq, int> MinionTargetIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static bool Live(Minion minion) =>
			minion != null && !minion.ToBeDestroyed && !minion.IsDead && !minion.Untouchable;

		private static IEnumerable<Minion> Row(Controller controller) =>
			controller.BoardZone.GetAll().Where(minion => !(minion is Location));

		private static void SetStats(Minion minion, int attack, int health)
		{
			Effects.SetAttack(attack).ApplyTo(minion);
			Effects.SetMaxHealth(health).ApplyTo(minion);
			minion.Health = health;
		}

		private static IPlayable RemoveFromDeck(Controller controller, string cardId)
		{
			IPlayable card = controller.DeckZone.FirstOrDefault(playable => playable.Card.Id == cardId);
			return card == null ? null : controller.DeckZone.Remove(card);
		}

		private static int FriendlyCharacterSpells(Controller controller) =>
			controller.PlayHistory.Count(entry =>
				entry.SourceController == controller.PlayerId &&
				entry.SourceCard.Type == CardType.SPELL &&
				entry.TargetController == controller.PlayerId);

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [SCH_135] Turalyon, the Tenured - Rush. Whenever this attacks a minion, set the defender's Attack and Health to 3.
			cards["SCH_135"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (g.CurrentEventData?.EventTarget is Minion defender && defender.Controller == c.Opponent &&
							defender.Zone == c.Opponent.BoardZone && !defender.IsDead)
							SetStats(defender, 3, 3);
					})
				}
			});

			// [SCH_139] Devout Pupil - Divine Shield, Taunt. Costs (1) less for each spell cast on a friendly character this game.
			cards["SCH_139"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => FriendlyCharacterSpells(p.Controller))
			});

			// [SCH_142] Voracious Reader - At the end of your turn, draw until you have 3 cards.
			cards["SCH_142"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						while (c.HandZone.Count < 3)
							if (Generic.Draw(c) == null)
								break;
					})
				}
			});

			// [SCH_149] Argent Braggart - Battlecry: Set this minion's Attack and Health to the highest in the battlefield.
			cards["SCH_149"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion braggart))
						return;
					Minion[] battlefield = Row(c).Concat(Row(c.Opponent)).Where(Live).ToArray();
					if (battlefield.Length == 0)
						return;
					SetStats(braggart, battlefield.Max(minion => minion.AttackDamage),
						battlefield.Max(minion => minion.Health));
				})
			});

			// [SCH_162] Vectus - Battlecry: Summon two 1/1 Whelps. Each gains a Deathrattle from a friendly minion that died this game.
			cards["SCH_162"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Minion> dead = c.GraveyardZone.OfType<Minion>()
						.Where(minion => minion.Card.Power?.DeathrattleTask != null)
						.ToList();
					for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
					{
						Minion whelp = BreakingOutMechanics.Summon(g, c, s, Cards.FromId("SCH_162t"));
						Minion selected = StrangeEnergyMinionsCardsGen.RandomOf(g, dead);
						if (whelp != null && selected != null)
						{
							Generic.AddEnchantmentBlock(g, Cards.FromId("SCH_162e"), (IPlayable)s,
								whelp, entityId: selected.Id);
							dead.Remove(selected);
						}
					}
				})
			});
			cards["SCH_162e"] = new CardDef(new Power
			{
				DeathrattleTask = ActivateCapturedDeathrattleTask.Task
			});
			cards["SCH_162t"] = new CardDef();

			// [SCH_181] Archwitch Willow - Battlecry: Summon a random Demon from your hand and deck.
			cards["SCH_181"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!c.BoardZone.IsFull)
					{
						IPlayable handDemon = StrangeEnergyMinionsCardsGen.RandomOf(g, c.HandZone
							.Where(p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.DEMON)).ToArray());
						if (handDemon != null)
							Generic.SummonBlock(g, (Minion)c.HandZone.Remove(handDemon), -1, s);
					}
					if (!c.BoardZone.IsFull)
					{
						IPlayable deckDemon = StrangeEnergyMinionsCardsGen.RandomOf(g, c.DeckZone
							.Where(p => p.Card.Type == CardType.MINION && p.Card.IsRace(Race.DEMON)).ToArray());
						if (deckDemon != null)
							Generic.SummonBlock(g, (Minion)c.DeckZone.Remove(deckDemon), -1, s);
					}
				})
			});

			// [SCH_244] Teacher's Pet - Taunt. Deathrattle: Summon a random 3-Cost Beast.
			cards["SCH_244"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					GoldwingMinionsCardsGen.Summon(g, c, s,
						GoldwingMinionsCardsGen.RandomCard(g, card =>
							card.Type == CardType.MINION && card.Cost == 3 && card.IsRace(Race.BEAST))))
			});

			// [SCH_247] First Day of School - Add 2 random 1-Cost minions to your hand.
			cards["SCH_247"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
						GoldwingMinionsCardsGen.AddToHand(c, s,
							GoldwingMinionsCardsGen.RandomCard(g, card =>
								card.Type == CardType.MINION && card.Cost == 1));
				})
			});

			// [SCH_252] Marrowslicer - Battlecry: Shuffle 2 Soul Fragments into your deck.
			cards["SCH_252"] = new CardDef(new Power
			{
				PowerTask = new AddCardTo("SCH_307t", EntityType.DECK, 2)
			});

			// [SCH_271] Molten Blast - Deal 2 damage. Summon that many 1/1 Elementals.
			cards["SCH_271"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Spell spell) || !(t is ICharacter target))
						return;
					Generic.DamageCharFunc.Invoke(spell, target, 2, true);
					int amount = Generic.SpellDamageAmount(spell, 2);
					new SummonTask("SCH_271t", amount).Process(g, c, s, t, st);
				})
			});
			cards["SCH_271t"] = new CardDef();

			// [SCH_279] Trueaim Crescent - After your Hero attacks a minion, your minions attack it too.
			cards["SCH_279"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(g.CurrentEventData?.EventTarget is Minion target) ||
							target.IsDead || target.Zone != c.Opponent.BoardZone)
							return;
						foreach (Minion attacker in Row(c).Where(Live).Where(minion => minion.AttackDamage > 0)
							.OrderBy(minion => minion.OrderOfPlay).ToList())
						{
							if (target.IsDead || target.Zone != c.Opponent.BoardZone)
								break;
							int attacksBefore = attacker.NumAttacksThisTurn;
							bool exhaustedBefore = attacker.IsExhausted;
							// Trueaim attacks are extra attacks: they must not consume the minion's
							// normal attack allowance. The final argument skips the built-in death
							// phase; process it here before selecting the next attacker.
							Generic.AttackBlock.Invoke(c, attacker, target, true, true);
							attacker.NumAttacksThisTurn = attacksBefore;
							attacker.IsExhausted = exhaustedBefore;
							g.DeathProcessingAndAuraUpdate();
						}
					})
				}
			});

			// [SCH_283] Manafeeder Panthara - Battlecry: If you've used your Hero Power this turn, draw a card.
			cards["SCH_283"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.HeroPowerActivationsThisTurn > 0)
						Generic.Draw(c);
				})
			});

			// [SCH_307] School Spirits - Deal 2 damage to all minions. Shuffle 2 Soul Fragments into your deck.
			cards["SCH_307"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.ALLMINIONS, true),
					new AddCardTo("SCH_307t", EntityType.DECK, 2))
			});

			// [SCH_317] Playmaker - After you play a Rush minion, summon a copy with 1 Health remaining.
			cards["SCH_317"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(t is Minion played) || played == s || !Live(played) || !played.IsRush || c.BoardZone.IsFull)
							return;
						Minion copy = (Minion)Generic.Copy(c, s, played, Zone.PLAY, summon: false,
							copyNativeTags: true);
						if (copy == null)
							return;
						copy.Damage = Math.Max(0, copy.BaseHealth - 1);
						Generic.SummonBlock(g, copy, -1, s);
					})
				}
			});

			// [SCH_355] Shardshatter Mystic - Battlecry: Destroy a Soul Fragment in your deck to deal 3 damage to all other minions.
			cards["SCH_355"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable fragment = RemoveFromDeck(c, "SCH_307t");
					if (fragment == null)
						return;
					c.GraveyardZone.Add(fragment);
					new DamageTask(3, EntityType.ALLMINIONS_NOSOURCE).Process(g, c, s, t, st);
				})
			});

			// [SCH_357] Fel Guardians - Summon three 1/2 Demons with Taunt. Costs (1) less whenever a friendly minion dies.
			cards["SCH_357"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerActivation = TriggerActivation.HAND,
					TriggerSource = TriggerSource.MINIONS,
					SingleTask = new AddEnchantmentTask("SCH_357e", EntityType.SOURCE)
				},
				PowerTask = new SummonTask("SCH_357t", 3)
			});
			cards["SCH_357e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });
			cards["SCH_357t"] = new CardDef();

			// [SCH_400] Mozaki, Master Duelist - After you cast a spell, gain Spell Damage +1.
			cards["SCH_400"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new AddEnchantmentTask("SCH_400e2", EntityType.SOURCE)
				}
			});
			cards["SCH_400e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1))
			});

			// [SCH_426] Infiltrator Lilian - Stealth. Deathrattle: Summon a 4/2 Forsaken Lilian that attacks a random enemy.
			cards["SCH_426"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.BoardZone.IsFull)
						return;
					GoldwingMinionsCardsGen.Summon(g, c, s, Cards.FromId("SCH_426t"));
					Minion forsaken = c.BoardZone.LastOrDefault(minion => minion.Card.Id == "SCH_426t");
					if (!Live(forsaken))
						return;
					List<ICharacter> enemies = StrangeEnergyMinionsCardsGen.Row(c.Opponent).Cast<ICharacter>()
						.Concat(new[] { (ICharacter)c.Opponent.Hero })
						.Where(character => !character.ToBeDestroyed && character.Health > 0)
						.ToList();
					ICharacter target = StrangeEnergyMinionsCardsGen.RandomOf(g, enemies);
					if (target != null)
						Generic.AttackBlock.Invoke(c, forsaken, target, true, false);
				})
			});
			cards["SCH_426t"] = new CardDef();

			// [SCH_513] Brittlebone Destroyer - Battlecry: If your hero's Health changed this turn, destroy a minion.
			cards["SCH_513"] = new CardDef(MinionTargetIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c[AngstyRhapsodyCardsGen.HealthChangedTurn] == g.Turn && t is Minion target)
						target.Destroy();
				})
			})
			{
				TargetingAvailability = (c, card) => c[AngstyRhapsodyCardsGen.HealthChangedTurn] == c.Game.Turn
			};

			// [SCH_517] Shadowlight Scholar - Battlecry: Destroy a Soul Fragment in your deck to deal 3 damage.
			cards["SCH_517"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is ICharacter target))
						return;
					IPlayable fragment = RemoveFromDeck(c, "SCH_307t");
					if (fragment == null)
						return;
					c.GraveyardZone.Add(fragment);
					Generic.DamageCharFunc.Invoke((IPlayable)s, target, 3, false);
				})
			});

			// [SCH_522] Steeldancer - Battlecry: Summon a random minion with Cost equal to your weapon's Attack.
			cards["SCH_522"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.Hero.Weapon == null)
						return;
					GoldwingMinionsCardsGen.Summon(g, c, s,
						GoldwingMinionsCardsGen.RandomCard(g, card =>
							card.Type == CardType.MINION && card.Cost == c.Hero.Weapon.AttackDamage));
				})
			});

			// [SCH_525] In Formation! - Add 2 random Taunt minions to your hand.
			cards["SCH_525"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
						GoldwingMinionsCardsGen.AddToHand(c, s,
							GoldwingMinionsCardsGen.RandomCard(g, card =>
								card.Type == CardType.MINION && card.Taunt));
				})
			});
		}
	}
}
