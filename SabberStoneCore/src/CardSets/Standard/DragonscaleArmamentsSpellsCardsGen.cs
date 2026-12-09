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
using M69 = SabberStoneCore.CardSets.Standard.CardEventCounters;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;
using M86 = SabberStoneCore.CardSets.Standard.CataclysmMechanics;
using L = SabberStoneCore.CardSets.Standard.LocationMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Spells and the location with different activation and spell effects.</summary>
	internal static class DragonscaleArmamentsSpellsCardsGen
	{
		private const int FireSchool = 2, NatureSchool = 4;

		private static readonly Dictionary<PlayReq, int> Minion = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyMinion = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [EDR_251] Dragonscale Armaments - Draw a spell that started in your deck and one that didn't.
			cards["EDR_251"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> spells = c.DeckZone.Where(p => p.Card.Type == CardType.SPELL).ToList();
					IPlayable started = M74.RandomOf(g, spells.Where(p => !M69.DidNotStartInDeck(p)).ToList());
					if (started != null) Generic.Draw(c, started);
					IPlayable other = M74.RandomOf(g, spells.Where(p => p != started && M69.DidNotStartInDeck(p)).ToList());
					if (other != null) Generic.Draw(c, other);
				})
			});

			// [CATA_EVENT_402] Deadly Bribe - Destroy a minion and give your opponent a Coin. Combo: You get one too.
			cards["CATA_EVENT_402"] = new CardDef(Minion, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion m) m.Destroy();
					M86.AddCoin(c.Opponent, s);
				}),
				ComboTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion m) m.Destroy();
					M86.AddCoin(c.Opponent, s);
					M86.AddCoin(c, s);
				})
			});

			// [BE_EVENT_101] Arrival of the Titans - Draw 2 spells. Refresh 6 Mana Crystals. You can only play spells for the rest of the turn.
			cards["BE_EVENT_101"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
						M74.DrawWhere(g, c, p => p.Card.Type == CardType.SPELL);
					c.UsedMana = Math.Max(0, c.UsedMana - 6);
					c[M86.OnlySpellsUntil] = g.Turn;
				})
			});

			// [CATA_452] Spellweaver's Brilliance - Summon a 6/6 Dragon. Costs (1) less for each damage you dealt with spells this turn.
			cards["CATA_452"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => M86.SpellDamageThisTurn(p.Controller)),
				PowerTask = new SummonTask("CATA_452t")
			});

			// [TLC_601] Shellnado - Spend up to 5 Armor. For each spent, deal 1 damage to all minions.
			cards["TLC_601"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int spent = Math.Min(5, c.Hero.Armor);
					c.Hero.Armor -= spent;
					for (int i = 0; i < spent; i++)
						foreach (Minion m in M86.AllMinions(c))
							M86.Hit(s, m, 1);
				})
			});

			// [DINO_417] Soulrest Ceremony - Give your minions +1 Attack and Rush. They die at the end of your turn.
			cards["DINO_417"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M74.Row(c).ToList())
						M74.Enchant(g, s, m, "DINO_417e");
				})
			});
			cards["DINO_417e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), Effects.Rush),
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					RemoveAfterTriggered = true,
					SingleTask = new DestroyTask(EntityType.TARGET)
				}
			});

			// [CATA_557] Sylvanas's Triumph - Deal 3 damage. If you've played another copy of this, hit all enemies instead.
			cards["CATA_557"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					bool another = c.PlayHistory.Any(e => e.SourceCard.Id == s.Card.Id && e.SourceId != s.Id);
					if (another)
						foreach (ICharacter enemy in M85.Enemies(c))
							M86.Hit(s, enemy, 3);
					else if (t is ICharacter target)
						M86.Hit(s, target, 3);
				})
			});

			// [CORE_BAR_311] Devouring Plague - Lifesteal. Deal 4 damage randomly split among all enemy minions.
			cards["CORE_BAR_311"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int total = s is Spell sp ? Generic.SpellDamageAmount(sp, 4) : 4;
					for (int i = 0; i < total; i++)
					{
						Minion m = M74.RandomOf(g, M85.EnemyMinions(c));
						if (m == null) break;
						M85.Hit(s, m, 1, false);
					}
				})
			});

			// [TSC_209] Whirlpool - Destroy all minions and all copies of them (wherever they are).
			cards["TSC_209"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Minion> board = M74.Row(c).Concat(M74.Row(c.Opponent)).ToList();
					var ids = new HashSet<string>(board.Select(m => m.Card.Id));
					foreach (Minion m in board) m.Destroy();
					foreach (Controller owner in new[] { c, c.Opponent })
					{
						foreach (IPlayable p in owner.HandZone.Where(p => ids.Contains(p.Card.Id)).ToList())
							Generic.RemoveFromZone.Invoke(owner, p);
						foreach (IPlayable p in owner.DeckZone.Where(p => ids.Contains(p.Card.Id)).ToList())
							Generic.RemoveFromZone.Invoke(owner, p);
					}
				})
			});

			// [CORE_SCH_512] Initiation - Deal 4 damage to a minion. If it dies, summon a new copy.
			cards["CORE_SCH_512"] = new CardDef(Minion, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion m)) return;
					Card card = m.Card;
					M86.Hit(s, m, 4);
					if (m.ToBeDestroyed || m.Health <= 0)
						M85.Summon(g, c, s, card);
				})
			});

			// [EDR_232] Typhoon - Each minion gets shuffled into a random player's deck.
			cards["EDR_232"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M86.AllMinions(c))
					{
						g.OnRandomHappened(true);
						Controller owner = g.Random.Next(2) == 0 ? c : c.Opponent;
						if (owner.DeckZone.IsFull)
						{
							m.Destroy();
							continue;
						}
						Generic.RemoveFromZone.Invoke(m.Controller, m);
						m.Reset();
						m.Controller = owner;
						m[GameTag.CONTROLLER] = owner.PlayerId;
						Generic.ShuffleIntoDeck.Invoke(owner, (IPlayable)s, m);
					}
				})
			});

			// [FIR_909] Bursting Shot - Deal 2 damage to three random enemies.
			cards["FIR_909"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (ICharacter enemy in M86.Shuffled(g, M85.Enemies(c)).Take(3))
						M86.Hit(s, enemy, 2);
				})
			});

			// [TLC_439] Wave of Tar - Deal 2 damage to all enemy minions. Enemy minions cost (2) more next turn.
			cards["TLC_439"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M85.EnemyMinions(c)) M86.Hit(s, m, 2);
					M74.Enchant(g, s, c, "TLC_439e2");
				})
			});
			cards["TLC_439e2"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.OP_HAND, Effects.AddCost(2)) { Condition = SelfCondition.IsMinion },
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = true,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						// only the end of the opponent's next turn removes it
						if (g.CurrentPlayer != c.Opponent) return;
						((Enchantment)s).Remove();
					})
				}
			});

			// [EDR_255] Renewing Flames - Lifesteal. Deal 5 damage to the lowest Health enemy, twice.
			cards["EDR_255"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
					{
						List<ICharacter> enemies = M85.Enemies(c);
						if (enemies.Count == 0) return;
						int low = enemies.Min(e => e.Health);
						ICharacter target = M74.RandomOf(g, enemies.Where(e => e.Health == low).ToList());
						M86.Hit(s, target, 5);
					}
				})
			});

			// [DINO_432] Panther Mask - Set a minion's stats to 5/4 and give it Stealth. Draw 2 cards.
			cards["DINO_432"] = new CardDef(Minion, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion m)
					{
						M74.Enchant(g, s, m, "DINO_432e");
						m.HasStealth = true;
					}
					Generic.Draw(c);
					Generic.Draw(c);
				})
			});
			cards["DINO_432e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(5), Effects.SetMaxHealth(4)) });

			// [EDR_874] Stellar Balance - Get a Moonfire and a Starfire. Give them Spell Damage +1.
			cards["EDR_874"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (string id in new[] { "CS2_008", "EX1_173" })
					{
						M85.AddToHand(c, s, Cards.FromId(id));
						IPlayable added = c.HandZone.LastOrDefault();
						if (added != null && added.Card.Id == id)
							M74.Enchant(g, s, added, "EDR_874e");
					}
				})
			});
			cards["EDR_874e"] = new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1)) });

			// [FIR_906] Overheat - Give your minions +1/+1. Discard a random Nature spell to give them +1/+1 more.
			cards["FIR_906"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int bonus = 1;
					IPlayable nature = M74.RandomOf(g, c.HandZone.Where(p => p.Card.Type == CardType.SPELL &&
						p.Card[GameTag.SPELL_SCHOOL] == NatureSchool && p != s).ToList());
					if (nature != null)
					{
						Generic.DiscardBlock.Invoke(c, nature);
						bonus = 2;
					}
					foreach (Minion m in M74.Row(c).ToList())
						for (int i = 0; i < bonus; i++)
							M74.Enchant(g, s, m, "FIR_906e");
				})
			});
			cards["FIR_906e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [FIR_910] Scorching Winds - Deal 3 damage. Discard a random Fire spell to deal 3 more.
			cards["FIR_910"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int damage = 3;
					IPlayable fire = M74.RandomOf(g, c.HandZone.Where(p => p.Card.Type == CardType.SPELL &&
						p.Card[GameTag.SPELL_SCHOOL] == FireSchool && p != s).ToList());
					if (fire != null)
					{
						Generic.DiscardBlock.Invoke(c, fire);
						damage = 6;
					}
					if (t is ICharacter target)
						M86.Hit(s, target, damage);
				})
			});

			// [TID_949] Front Lines - Summon a minion from each player's deck. Repeat until either side of the battlefield is full.
			cards["TID_949"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					while (!c.BoardZone.IsFull && !c.Opponent.BoardZone.IsFull)
					{
						bool any = false;
						foreach (Controller owner in new[] { c, c.Opponent })
						{
							IPlayable pick = M74.RandomOf(g, owner.DeckZone.Where(p => p.Card.Type == CardType.MINION).ToList());
							if (pick == null) continue;
							any = true;
							Card card = pick.Card;
							Generic.RemoveFromZone.Invoke(owner, pick);
							M85.Summon(g, owner, s, card);
						}
						if (!any) break;
					}
				})
			});

			// [CATA_567] Ascendance - Transform all friendly minions into ones that cost (1) more. They summon the originals when they die.
			cards["CATA_567"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M74.Row(c).ToList())
					{
						int original = m.Card.AssetId;
						int pos = m.ZonePosition;
						Card next = M86.RandomMinion(g, p => p.Cost == m.Card.Cost + 1);
						if (next == null) continue;
						Generic.TransformBlock.Invoke(c, next, m);
						M74.Enchant(g, s, c.BoardZone[pos], "CATA_567e", original);
					}
				})
			});
			cards["CATA_567e"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					Card card = t is Enchantment e ? Cards.FromAssetId(e[GameTag.TAG_SCRIPT_DATA_NUM_1]) : null;
					if (card != null) M85.Summon(g, c, s, card);
				})
			});

			// [DINO_414] Tribute Dance - Choose a minion. Choose a different minion to transform it into.
			cards["DINO_414"] = new CardDef(Minion, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion first)) return;
					List<Minion> others = M86.AllMinions(c).Where(m => m != first).ToList();
					if (others.Count == 0) return;
					s[M86.DanceTarget] = first.Id;
					Generic.QueueChoice(c, new Choice(c)
					{
						ChoiceType = ChoiceType.GENERAL,
						ChoiceAction = ChoiceAction.STACK,
						Choices = others.Select(m => m.Id).ToList(),
						SourceId = s.Id,
						AfterChooseTask = new CustomTask((cg, cc, source, chosen, stack) =>
						{
							if (cg.IdEntityDic.TryGetValue(((IPlayable)source)[M86.DanceTarget], out IPlayable orig) && orig is Minion om)
								Generic.TransformBlock.Invoke(om.Controller, chosen.Card, om);
						})
					});
				})
			});

			// [TLC_440] Cryosleep - Deal 4 damage and draw a card. Kindred: Draw another.
			cards["TLC_440"] = new CardDef(AnyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int kindred = M64.KindredCount(c, s.Card);
					if (t is ICharacter target) M86.Hit(s, target, 4);
					Generic.Draw(c);
					for (int i = 0; i < kindred; i++) Generic.Draw(c);
				})
			});

			// [TLC_815] Gravedawn Voidbulb - Summon a random 4-Cost minion and give it Taunt. Kindred: Do it again.
			cards["TLC_815"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int kindred = M64.KindredCount(c, s.Card);
					for (int i = 0; i < 1 + kindred; i++)
					{
						Minion m = M85.Summon(g, c, s, M86.RandomMinion(g, p => p.Cost == 4));
						if (m != null) M74.Enchant(g, s, m, "TLC_815e");
					}
				})
			});
			cards["TLC_815e"] = new CardDef(new Power { Enchant = new Enchant(Effects.TauntEff) });

			// [TLC_236] Hybridization - Draw a 1, 2, 3, and 4-Cost minion. Kindred: They cost (1) less.
			cards["TLC_236"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int kindred = M64.KindredCount(c, s.Card);
					for (int cost = 1; cost <= 4; cost++)
					{
						IPlayable drawn = M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION && p.Card.Cost == cost);
						if (drawn != null)
							for (int i = 0; i < kindred; i++) M85.ReduceCost(g, s, drawn, 1);
					}
				})
			});

			// [LEG_RLK_715] Runeforging - Draw a weapon. Spend a Corpse to reduce its Cost by (1).
			cards["LEG_RLK_715"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable weapon = M74.DrawWhere(g, c, p => p.Card.Type == CardType.WEAPON);
					if (weapon != null && c.TrySpendCorpses(1))
						M85.ReduceCost(g, s, weapon, 1);
				})
			});

			// [FIR_941] Searing Reflection - Draw a minion. Summon an 8/8 copy of it with Divine Shield.
			cards["FIR_941"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = M74.DrawWhere(g, c, p => p.Card.Type == CardType.MINION);
					if (drawn == null) return;
					Minion copy = M85.Summon(g, c, s, drawn.Card);
					if (copy == null) return;
					M74.Enchant(g, s, copy, "FIR_941e1");
					copy.HasDivineShield = true;
				})
			});
			cards["FIR_941e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(8), Effects.SetMaxHealth(8)) });

			// [BT_128] Fungal Fortunes - Draw 3 cards. Discard any minions drawn.
			cards["BT_128"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var drawn = new List<IPlayable>();
					for (int i = 0; i < 3; i++)
					{
						IPlayable d = Generic.Draw(c);
						if (d != null) drawn.Add(d);
					}
					foreach (IPlayable d in drawn.Where(d => d.Card.Type == CardType.MINION && d.Zone == c.HandZone))
						Generic.DiscardBlock.Invoke(c, d);
				})
			});

			// [BT_129] Germination - Summon a copy of a friendly minion. Give the copy Taunt.
			cards["BT_129"] = new CardDef(FriendlyMinion, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion m)) return;
					Minion copy = M85.Summon(g, c, s, m.Card);
					if (copy != null) M74.Enchant(g, s, copy, "BT_129e");
				})
			});
			cards["BT_129e"] = new CardDef(new Power { Enchant = new Enchant(Effects.TauntEff) });

			// [WC_017] Savory Deviate Delight - Transform a minion in both players' hands into a Pirate or Stealth minion.
			cards["WC_017"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Controller owner in new[] { c, c.Opponent })
					{
						IPlayable target = M74.RandomOf(g, owner.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList());
						if (target == null) continue;
						Card card = M86.RandomMinion(g, p => p.IsRace(Race.PIRATE) || p.Stealth);
						if (card != null) Generic.ChangeEntityBlock.Invoke(owner, target, card, true);
					}
				})
			});

			// [REV_923] Muck Pools - (Location) Transform a friendly minion into one that costs (1) more.
			cards["REV_923"] = new CardDef(FriendlyMinion, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion m)) return;
					Card next = M86.RandomMinion(g, p => p.Cost == m.Card.Cost + 1);
					if (next != null) Generic.TransformBlock.Invoke(c, next, m);
				})
			});
			L.Targets("REV_923", (l, t) => L.IsFriendlyMinion(l, t) && !(t is Location));

			// [JAIL_EVENT_101] Soul Immolation - Your Hero Power becomes 'Collapsing Star'. If it already is, increase its damage by 1.
			cards["JAIL_EVENT_101"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					HeroPower current = c.Hero.HeroPower;
					if (current != null && current.Card.Id == "JAIL_EVENT_101hp")
					{
						current[GameTag.TAG_SCRIPT_DATA_NUM_1]++;
						return;
					}
					new ReplaceHeroPower(Cards.FromId("JAIL_EVENT_101hp")).Process(g, c, s, t, st);
				})
			});
			cards["JAIL_EVENT_101hp"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					ICharacter target = M74.RandomOf(g, M85.Enemies(c));
					if (target != null) M85.Hit(s, target, Math.Max(2, s[GameTag.TAG_SCRIPT_DATA_NUM_1]), false);
				}),
				Trigger = new Trigger(TriggerType.SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p.Card.IsRace(Race.DEMON)),
					SingleTask = new CustomTask((g, c, s, t, st) => c.Hero.HeroPower.IsExhausted = false)
				}
			});
		}
	}
}
