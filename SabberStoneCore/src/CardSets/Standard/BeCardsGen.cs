// Hearthstone game data © Blizzard Entertainment. All rights reserved.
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
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M68 = SabberStoneCore.CardSets.Standard.DeckMechanics;
using M69 = SabberStoneCore.CardSets.Standard.CardEventCounters;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// remaining roots of the BE batch: Death Knight runes and health stealing,
	/// hand/deck manipulation, the weapon that casts a discovered spell, the Fetid Devourer
	/// hand transformation and the permanent board effects.
	/// </summary>
	internal static class BeCardsGen
	{
		private const int Blood = (int)GameTag.COST_BLOOD;
		private const int Frost = (int)GameTag.COST_FROST;
		private const int Unholy = (int)GameTag.COST_UNHOLY;

		private const GameTag SpellManaSpent = (GameTag)90720;
		private const GameTag ProtoPandarenBusy = (GameTag)90721;
		private const GameTag CopiedDeathrattleLeft = (GameTag)90722;
		private const GameTag CopiedDeathrattleRight = (GameTag)90723;
		private const GameTag StoredSpell = (GameTag)90724;
		private const GameTag RavitzRight = (GameTag)90725;

		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static bool Alive(ICharacter character) =>
			character != null && !character.ToBeDestroyed && character.Health > 0;

		private static Minion Summon(Game g, Controller c, IEntity source, string id)
		{
			if (c.BoardZone.IsFull)
				return null;
			var minion = (Minion)Entity.FromCard(c, Cards.FromId(id), new EntityData
			{
				{ GameTag.ZONE, (int)Zone.PLAY },
				{ GameTag.DISPLAYED_CREATOR, source.Id }
			});
			Generic.SummonBlock.Invoke(g, minion, -1, source);
			return minion.Zone?.Type == Zone.PLAY ? minion : null;
		}

		private static void FreezeConstructs(Controller c)
		{
			foreach (Minion minion in M74.Row(c).Where(m => m.Card.Id == "BE_254" && !m.ToBeDestroyed))
				minion.IsFrozen = true;
		}

		private static void UnfreezeConstructs(Controller c)
		{
			foreach (Minion minion in M74.Row(c).Where(m => m.Card.Id == "BE_254"))
				minion.IsFrozen = false;
		}

		private static void FinishIsiset(Controller c, IEntity source)
		{
			UnfreezeConstructs(c);
			if (source is Enchantment enchantment)
				enchantment.Remove();
		}

		private static int RuneCount(Card card) =>
			card[(GameTag)Blood] + card[(GameTag)Frost] + card[(GameTag)Unholy];

		internal static Card[] ObjectiveCards() => new[]
		{
			new Card("BE_298e1", -90720, new[]
			{
				new Tag(GameTag.CARDNAME, CardTextCatalog.Get("LETL_556e", "CARDNAME", "XML255")), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT)
			}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]),
			new Card("BE_298e2", -90721, new[]
			{
				new Tag(GameTag.CARDNAME, "Reborn"), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT)
			}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]),
			new Card("BE_298e3", -90722, new[]
			{
				new Tag(GameTag.CARDNAME, CardTextCatalog.Get("EX1_084e", "CARDNAME", "XML255")), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT)
			}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]),
			new Card("BE_259e", -90723, new[]
			{
				new Tag(GameTag.CARDNAME, CardTextCatalog.Get("BE_259", "CARDNAME", "XML255")), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT)
			}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]),
			new Card("BE_230e", -90724, new[]
			{
				new Tag(GameTag.CARDNAME, CardTextCatalog.Get("BE_230", "CARDNAME", "XML255")), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT)
			}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0]),
			new Card("BE_230e2", -90725, new[]
			{
				new Tag(GameTag.CARDNAME, "Immune while attacking"), new Tag(GameTag.CARDTYPE, (int)CardType.ENCHANTMENT)
			}, new Dictionary<PlayReq, int>(), new string[0], new Tag[0])
		};

		/// <summary>Applies the right-most Immune-while-attacking enchantment and removes the previous one.</summary>
		private static void RefreshRavitz(Game g, Controller c, IEntity source)
		{
			Minion right = M74.Row(c).Where(Alive)
				.OrderBy(m => m.ZonePosition).LastOrDefault();
			int previous = c[RavitzRight];
			if (previous == (right?.Id ?? 0))
				return;
			if (previous > 0 && g.IdEntityDic.TryGetValue(previous, out IPlayable oldPlayable) &&
				oldPlayable.AppliedEnchantments != null)
				for (int i = oldPlayable.AppliedEnchantments.Count - 1; i >= 0; i--)
					if (oldPlayable.AppliedEnchantments[i].Card.Id == "BE_230e2")
						oldPlayable.AppliedEnchantments[i].Remove();
			if (source == null)
			{
				c[RavitzRight] = 0;
				return;
			}
			c[RavitzRight] = right?.Id ?? 0;
			if (right != null)
				Generic.AddEnchantmentBlock(g, Cards.FromId("BE_230e2"), (IPlayable)source, right);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [BE_298] Scion of Insight - Discover a Blood, Frost or Unholy card; gain the
			// keyword of every rune it has (replay 43e9bd67: a Frost+Unholy pick gave Reborn+Rush).
			cards["BE_298"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c, p => RuneCount(p) > 0);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (!(t2 is IPlayable picked))
								return;
							if (picked.Card[(GameTag)Blood] > 0)
								M74.Enchant(g2, s2, s2, "BE_298e1");
							if (picked.Card[(GameTag)Frost] > 0)
								M74.Enchant(g2, s2, s2, "BE_298e2");
							if (picked.Card[(GameTag)Unholy] > 0)
								M74.Enchant(g2, s2, s2, "BE_298e3");
						}));
				})
			});
			cards["BE_298e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.Lifesteal) });
			cards["BE_298e2"] = new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.REBORN, EffectOperator.SET, 1)) });
			cards["BE_298e3"] = new CardDef(new Power { Enchant = new Enchant(Effects.Rush) });

			// [BE_287] G'huun - Steal 6 Health split among the lowest Health enemies.
			// Each Blood Rune on a card played this game adds one point (replay a9ba1472: 18 runes -> 6+18=24).
			cards["BE_287"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int total = 6;
					foreach (PlayHistoryEntry entry in c.PlayHistory)
						if (entry.SourceId != s.Id)
							total += entry.SourceCard[(GameTag)Blood];
					if (!(s is Minion self))
						return;
					for (int i = 0; i < total; i++)
					{
						List<ICharacter> enemies = M74.Row(c.Opponent).Where(Alive).Cast<ICharacter>()
							.Append(c.Opponent.Hero).Where(Alive).ToList();
						if (enemies.Count == 0)
							return;
						int lowest = enemies.Min(p => p.Health);
						ICharacter target = M74.RandomOf(g, enemies.Where(p => p.Health == lowest).ToList());
						Generic.DamageCharFunc.Invoke(self, target, 1, false);
						if (self.Zone?.Type == Zone.PLAY)
							M74.Enchant(g, s, self, "BE_287e");
					}
				})
			});
			cards["BE_287e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(1)) });
			cards["BE_287e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(-1)) });

			// [BE_055] Archaedas - Discover a spell; the picked card becomes the 3/3 weapon BE_055t
			// with the picked spell's Cost. The weapon casts a copy of that spell after an attack.
			cards["BE_055"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c, p => p.Type == CardType.SPELL);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (!(t2 is IPlayable picked))
								return;
							Card spell = picked.Card;
							Generic.ChangeEntityBlock.Invoke(c2, picked, Cards.FromId("BE_055t"), true);
							if (g2.IdEntityDic.TryGetValue(picked.Id, out IPlayable weapon))
							{
								weapon[StoredSpell] = spell.AssetId;
								Effects.SetCost(spell.Cost).ApplyTo(weapon);
							}
						}));
				})
			});
			cards["BE_055t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is IPlayable weapon))
							return;
						Card spell = Cards.FromAssetId(weapon[StoredSpell]);
						if (spell != null)
							M69.Recast(g, c, weapon, spell, preferEnemyTargets: true);
					})
				}
			});

			// [BE_196] Befuddled Summoner - at the end of your turn, summon a copy of a random
			// enemy minion; the copy attacks the original.
			cards["BE_196"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Minion original = M74.RandomOf(g, M74.Row(c.Opponent).Where(Alive).ToList());
						if (original == null || c.BoardZone.IsFull)
							return;
						if (!(Generic.Copy(c, s, original, Zone.PLAY) is Minion copy) || copy.Zone?.Type != Zone.PLAY)
							return;
						EventMetaData outer = g.CurrentEventData;
						Generic.AttackBlock.Invoke(c, copy, original, true, false);
						c.NumOptionsPlayedThisTurn--;
						g.CurrentEventData = outer;
					})
				}
			});

			// [BE_997] Proto-Pandaren - after a card enters your hand except from this, give both
			// players a random spell. The busy tag prevents the spells given by this card from
			// triggering it again.
			cards["BE_997"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ZONE)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p.Zone?.Type == Zone.HAND),
					// "except from this" lives on the trigger shell, so an Assemble result that keeps this top half
					// with another bottom (Rajh replay f68ad3d9: Fireballs from the power) does not retrigger itself.
					OwnerCondition = (owner, sender) => sender is IPlayable entered && entered != owner &&
						entered[GameTag.DISPLAYED_CREATOR] != owner.Id,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(t is IPlayable entered) || entered.Id == s.Id || c[ProtoPandarenBusy] != 0)
							return;
						c[ProtoPandarenBusy] = 1;
						try
						{
							M63.AddToHand(c, s, M63.RandomCard(g, p => p.Type == CardType.SPELL));
							M63.AddToHand(c.Opponent, s, M63.RandomCard(g, p => p.Type == CardType.SPELL));
						}
						finally
						{
							c[ProtoPandarenBusy] = 0;
						}
					})
				}
			});

			// [BE_259] Isiset - two 10/10 Constructs, Frozen until 15 Mana is spent on spells.
			cards["BE_259"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
					{
						Minion construct = Summon(g, c, s, "BE_254");
						if (construct != null)
							construct.IsFrozen = true;
					}
					new AddEnchantmentTask("BE_259e", EntityType.CONTROLLER).Process(g, c, s, t, st);
				})
			});
			cards["BE_259e"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.TURN_START)
					{
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							if (c[SpellManaSpent] < 15)
								FreezeConstructs(c);
							else
								FinishIsiset(c, s);
						})
					},
					new Trigger(TriggerType.MANA_SPENT)
					{
						Condition = new SelfCondition(p => p is Spell),
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							if (!(t is Spell spell) || spell.Controller != c)
								return;
							c[SpellManaSpent] += spell.PlayedManaCost;
							if (c[SpellManaSpent] >= 15)
								FinishIsiset(c, s);
						})
					})
			});

			// [BE_565] Broodqueen Sha'kar - if 5 friendly minions died this turn, your Rush
			// minions have Charge for the rest of the game.
			cards["BE_565"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.NumFriendlyMinionsThatDiedThisTurn >= 5)
						new AddEnchantmentTask("BE_565e", EntityType.CONTROLLER).Process(g, c, s, t, st);
				})
			});
			cards["BE_565e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.BOARD, Effects.Charge)
				{
					Condition = SelfCondition.HasRush,
					Restless = true
				}
			});
			cards["BE_565e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Charge) });

			// [BE_230] Ravitz - the left-most minion has Rush (a board aura), the right-most
			// is Immune while attacking (a native enchantment, since AuraEffects has no slot
			// for IMMUNE_WHILE_ATTACKING).  A controller enchantment refreshes the right-most
			// pick after every play, summon and death.
			cards["BE_230"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.BOARD, Effects.Rush)
				{
					Condition = new SelfCondition(p => p is Minion &&
						p.Controller.BoardZone.FirstOrDefault(m => m.Card.Type == CardType.MINION) == p),
					Restless = true
				},
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					new AddEnchantmentTask("BE_230e", EntityType.CONTROLLER).Process(g, c, s, t, st);
					RefreshRavitz(g, c, s);
				})
			});
			var refreshRavitz = new CustomTask((g, c, s, t, st) =>
			{
				if (!M74.Row(c).Any(m => m.Card.Id == "BE_230"))
				{
					RefreshRavitz(g, c, null);
					if (s is Enchantment enchantment)
						enchantment.Remove();
					return;
				}
				RefreshRavitz(g, c, s);
			});
			cards["BE_230e"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.AFTER_PLAY_MINION) { TriggerSource = TriggerSource.FRIENDLY, SingleTask = refreshRavitz },
					new Trigger(TriggerType.AFTER_SUMMON) { TriggerSource = TriggerSource.FRIENDLY, SingleTask = refreshRavitz },
					new Trigger(TriggerType.DEATH) { TriggerSource = TriggerSource.FRIENDLY, SingleTask = refreshRavitz })
			});
			cards["BE_230e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.IMMUNE_WHILE_ATTACKING, EffectOperator.SET, 1))
			});

			// [BE_250] Discs of Norgannon - move all spells in the deck to the top, then every turn
			// choose to draw from the top or the bottom.
			cards["BE_250"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> deck = c.DeckZone.ToList();
					M68.Reorder(c, deck.Where(p => p.Card.Type != CardType.SPELL)
						.Concat(deck.Where(p => p.Card.Type == CardType.SPELL)).ToList());
					new AddEnchantmentTask("BE_250e", EntityType.CONTROLLER).Process(g, c, s, t, st);
				})
			});
			cards["BE_250e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (c.DeckZone.IsEmpty)
							return;
						Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK,
							new[] { Cards.FromId("BE_250t"), Cards.FromId("BE_250t2") },
							new CustomTask((g2, c2, s2, t2, st2) =>
							{
								if (!(t2 is IPlayable picked) || picked.Card.Id != "BE_250t2")
									return;
								List<IPlayable> deck = c2.DeckZone.ToList();
								IPlayable bottom = deck[0];
								deck.RemoveAt(0);
								deck.Add(bottom);
								M68.Reorder(c2, deck);
							}));
					})
				}
			});

			// [BE_850t] Curious Grimlynx - summon BE_850 with the opposite stats of this minion.
			cards["BE_850t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion self))
						return;
					Minion beast = Summon(g, c, s, "BE_850");
					if (beast == null)
						return;
					beast.AttackDamage = self.Health;
					beast.Health = self.AttackDamage;
				})
			});

			// Choice/Summon tokens: their text is carried by the parent card.
			cards["BE_250t"] = new CardDef();
			cards["BE_250t2"] = new CardDef();
			cards["BE_254"] = new CardDef();
			cards["BE_850"] = new CardDef();

			// Primal Rockfang copies the effects each neighbor currently has.
			cards["BE_731"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion self))
						return;
					BoardZone board = c.BoardZone;
					int pos = self.ZonePosition;
					void AddCaptured(Card effect, Card payload, int scriptTag1 = 0, int scriptTag2 = 0)
					{
						if (effect == null || effect.Id == "BE_731" || effect.Power?.DeathrattleTask == null)
							return;
						Enchantment copy = Enchantment.GetInstance(c, self, self, Cards.FromId("LOE_019e"),
							scriptTag1, scriptTag2);
						copy.CapturedDeathrattleCard = effect;
						copy.CapturedCard = payload;
					}

					void CopyFrom(Minion adjacent)
					{
						if (!adjacent.HasDeathrattle)
							return;
						if (!adjacent.IsSilenced)
						{
							if (adjacent.Card.Id == "BE_731")
							{
								// Existing entities may still carry the original captured card tags.
								Card left = Cards.FromAssetId(adjacent[CopiedDeathrattleLeft]);
								Card right = Cards.FromAssetId(adjacent[CopiedDeathrattleRight]);
								AddCaptured(left, left);
								AddCaptured(right, right);
							}
							else
								AddCaptured(adjacent.Card, adjacent.Card);
						}

						foreach (Enchantment enchantment in adjacent.AppliedEnchantments ?? Enumerable.Empty<Enchantment>())
							AddCaptured(ActivateCapturedDeathrattleTask.GetDeathrattleCard(enchantment),
								enchantment.CapturedCard ?? adjacent.Card, enchantment.ScriptTag1, enchantment.ScriptTag2);
					}

					if (pos > 0)
						CopyFrom(board[pos - 1]);
					if (pos < board.Count - 1)
						CopyFrom(board[pos + 1]);
				}),
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is IPlayable self))
						return;
					foreach (GameTag tag in new[] { CopiedDeathrattleLeft, CopiedDeathrattleRight })
					{
						Card card = Cards.FromAssetId(self[tag]);
						if (card?.Id == "BE_731")
							continue;
						ISimpleTask task = card?.Power?.DeathrattleTask;
						if (task != null)
							g.TaskQueue.Enqueue(task, c, s, null);
					}
				})
			});
		}
	}
}
