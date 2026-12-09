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
using M = SabberStoneCore.CardSets.Standard.CardEventCounters;
using MinionPlayFixture = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Effects based on <see cref="CardEventCounters"/> and play history. Play requirements follow the card text.
	/// </summary>
	internal static class CountersCardsGen
	{
		/// <summary>Engine-only tag on Scenic Vista (VAC_519t3): the play-log mark.</summary>
		private const GameTag VistaMark = (GameTag)90138;

		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static bool IsNaga(Card card) => card.Type == CardType.MINION && card.IsRace(Race.NAGA);

		private static bool IsNatureSpell(Card card) =>
			card.Type == CardType.SPELL && card[GameTag.SPELL_SCHOOL] == M.NatureSpellSchool;

		private static void Holding(IDictionary<string, CardDef> cards, string id, CardDef def)
		{
			M.HoldingCards.Add(id);
			cards[id] = def;
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			HeroCounters(cards);
			WhileHolding(cards);
			SpellHistory(cards);
			GameCounters(cards);
			BattlecryMemory(cards);
			StartingDeck(cards);
		}

		private static void HeroCounters(IDictionary<string, CardDef> cards)
		{
			// [TTN_462] Imprisoned Horror - Costs (1) less for each damage you've taken on your turns this game.
			cards["TTN_462"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller[M.DamageOnOwnTurns])
			});

			// [SCH_140] Flesh Giant - Costs (1) less for each time your hero's Health changed during your turns.
			cards["SCH_140"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller[M.HealthChangesOnOwnTurns])
			});

			// [TTN_469] Stoneskin Armorer - Battlecry: If your Armor changed this turn, draw 2 cards.
			cards["TTN_469"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (M.ArmorChangedThisTurn(c))
						new DrawTask(2).Process(g, c, s, t, st);
				})
			});

			// [VAC_945] Party Planner Vona - Battlecry: If you've taken 8 damage on your turns, summon Ourobos.
			cards["VAC_945"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c[M.DamageOnOwnTurns] >= 8)
						MinionPlayFixture.Summon(g, c, s, Cards.FromId("VAC_945t"));
				})
			});
			// [VAC_945t] Ourobos, World Serpent - Taunt. Deathrattle: Give a minion in your hand "Deathrattle: Summon Ourobos."
			cards["VAC_945t"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					new IncludeTask(EntityType.HAND),
					new FilterStackTask(SelfCondition.IsMinion),
					new RandomTask(1, EntityType.STACK),
					new AddEnchantmentTask("VAC_945e", EntityType.STACK))
			});
			cards["VAC_945e"] = new CardDef(new Power
			{
				DeathrattleTask = new SummonTask("VAC_945t")
			});
		}

		private static void WhileHolding(IDictionary<string, CardDef> cards)
		{
			// [TSC_212] Handmaiden - Battlecry: If you've cast three spells while holding this, draw 3 cards.
			Holding(cards, "TSC_212", new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (M.SpellsWhileHeld((IPlayable)s).Count >= 3)
						new DrawTask(3).Process(g, c, s, t, st);
				})
			}));

			// [VAC_304] Tidepool Pupil - Battlecry: If you've cast 3 spells while holding this, Discover one of them.
			// The options: up to three different spells of those cast (random when more), as copies to the hand.
			Holding(cards, "VAC_304", new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Card> spells = M.SpellsWhileHeld((IPlayable)s);
					if (spells.Count < 3)
						return;
					Card[] distinct = spells.GroupBy(card => card.Id).Select(grp => grp.First()).ToArray();
					Card[] choices = distinct.Length <= 3 ? distinct : distinct.ChooseNElements(3, g.Random);
					g.OnRandomHappened(true);
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices, null);
				})
			}));

			// [TOY_054] Card Grader - Battlecry: If you've cast a spell while holding this, Discover a card from your deck.
			Holding(cards, "TOY_054", new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (M.SpellsWhileHeld((IPlayable)s).Count == 0)
						return;
					DeckMechanics.ShowDeckCards(g, c, s, DeckMechanics.DiscoverOptions(g, c),
						(g2, c2, s2, picked, copy, others) =>
						{
							if (picked != null)
								Generic.Draw(c2, picked);
						});
				})
			}));

			// [TSC_087] Commander Sivara - Battlecry: If you've cast three spells while holding this, add those spells
			// back to your hand. Replays: three cards come back also after 7 casts; the first three are taken.
			Holding(cards, "TSC_087", new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Card> spells = M.SpellsWhileHeld((IPlayable)s);
					if (spells.Count < 3)
						return;
					foreach (Card spell in spells.Take(3))
						MinionPlayFixture.AddToHand(c, s, spell);
				})
			}));

			// [DEEP_004] Mantle Shaper - Costs (1) less for each spell you've cast while holding this.
			Holding(cards, "DEEP_004", new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => M.SpellsWhileHeld(p).Count)
			}));

			// [TID_002] Herald of Nature - Battlecry: If you've cast a Nature spell while holding this, give your other
			// minions +1/+1.
			Holding(cards, "TID_002", new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!M.PlayedWhileHeld((IPlayable)s, IsNatureSpell))
						return;
					Card buff = Cards.FromId("TID_002e");
					foreach (Minion minion in c.BoardZone.ToList())
						if (minion != s)
							Generic.AddEnchantmentBlock(g, buff, (IPlayable)s, minion);
				})
			}));
			cards["TID_002e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [TIME_213] Primordial Overseer - Battlecry: If you've cast a Nature spell while holding this, gain +1/+1
			// and draw a card.
			Holding(cards, "TIME_213", new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!M.PlayedWhileHeld((IPlayable)s, IsNatureSpell))
						return;
					foreach (IEffect effect in Effects.AttackHealth_N(1))
						effect.ApplyTo((IPlayable)s);
					new DrawTask(1).Process(g, c, s, t, st);
				})
			}));

			// [CATA_131] Felwood Treant - Battlecry: Gain a temporary Mana Crystal. If you spent 4 Mana while holding
			// this, it's permanent. Replays: not ready = +1 mana this turn; ready = also +1 crystal kept.
			Holding(cards, "CATA_131", new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (M.ManaWhileHeld((IPlayable)s) >= 4)
						new ManaCrystalFullTask(1).Process(g, c, s, t, st);
					else
						new TempManaTask(1).Process(g, c, s, t, st);
				})
			}));

			// [CATA_132] Broodwatcher - Battlecry: Get two 3/3 Whelps with Taunt. If you spent 8 Mana while holding this,
			// summon them.
			Holding(cards, "CATA_132", new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card whelp = Cards.FromId("CATA_132t");
					bool summon = M.ManaWhileHeld((IPlayable)s) >= 8;
					for (int i = 0; i < 2; i++)
					{
						if (summon)
							MinionPlayFixture.Summon(g, c, s, whelp);
						else
							MinionPlayFixture.AddToHand(c, s, whelp);
					}
				})
			}));
			cards["CATA_132t"] = new CardDef();

			// [CATA_140] Merithra of the Dream - Battlecry: Fill your hand with random Dragons. If you spent 25 Mana while
			// holding this, they cost (1).
			Holding(cards, "CATA_140", new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					bool cheap = M.ManaWhileHeld((IPlayable)s) >= 25;
					while (!c.HandZone.IsFull)
					{
						Card dragon = MinionPlayFixture.RandomCard(g, card => card.Type == CardType.MINION && card.IsRace(Race.DRAGON));
						if (dragon == null)
							break;
						MinionPlayFixture.AddToHand(c, s, dragon);
						if (cheap)
							Effects.SetCost(1).ApplyAuraTo(c.HandZone[c.HandZone.Count - 1]);
					}
				})
			}));

			// [TIME_702] Ebb and Flow - Deal 3 damage. If you played a minion while holding this, gain 5 Armor.
			Holding(cards, "TIME_702", new CardDef(AnyTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(3, EntityType.TARGET, true),
					new CustomTask((g, c, s, t, st) =>
					{
						if (M.PlayedWhileHeld((IPlayable)s, card => card.Type == CardType.MINION))
							new ArmorTask(5).Process(g, c, s, t, st);
					}))
			}));

			// [TSC_058] Predation - Deal 2 damage. Costs (0) if you played a Naga while holding this.
			Holding(cards, "TSC_058", new CardDef(AnyTarget, new Power
			{
				Aura = new AdaptiveCostEffect(p => M.PlayedWhileHeld(p, IsNaga) ? p.Card.Cost : 0),
				PowerTask = new DamageTask(2, EntityType.TARGET, true)
			}));

			// [TSC_948] Gifts of Azshara - Draw a card. If you played a Naga while holding this, do it again.
			Holding(cards, "TSC_948", new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					bool again = M.PlayedWhileHeld((IPlayable)s, IsNaga);
					new DrawTask(again ? 2 : 1).Process(g, c, s, t, st);
				})
			}));

			// [WW_404] Oasis Outlaws - Discover a Naga. If you've played a Naga while holding this, reduce its Cost by (1).
			Holding(cards, "WW_404", new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					bool reduce = M.PlayedWhileHeld((IPlayable)s, IsNaga);
					MinionPlayFixture.Discover(IsNaga, afterPick: reduce
						? new CustomTask((g2, c2, s2, t2, st2) =>
							Generic.AddEnchantmentBlock(g2, Cards.FromId("SW_418e"), (IPlayable)s2, t2))
						: null).Process(g, c, s, t, st);
				})
			}));

			// [CAP_006] Tricks of the Trade - Deal 1 damage. If a Stealthed minion attacked while holding this, deal 3 instead.
			// Counted: friendly minions with Stealth when they attack.
			Holding(cards, "CAP_006", new CardDef(AnyTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int damage = M.StealthedAttackWhileHeld((IPlayable)s) ? 3 : 1;
					new DamageTask(damage, EntityType.TARGET, true).Process(g, c, s, t, st);
				})
			}));
		}

		private static void SpellHistory(IDictionary<string, CardDef> cards)
		{
			// [TOY_378] The Galactic Projection Orb - Recast a random spell of each Cost you've cast this game (targets
			// enemies if possible). Replays: costs in ascending order; the Orb itself is not recast.
			cards["TOY_378"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IGrouping<int, Card>> byCost = M.SpellsCast(c).Where(card => card.Id != "TOY_378")
						.GroupBy(card => card.Cost).OrderBy(grp => grp.Key).ToList();
					foreach (IGrouping<int, Card> grp in byCost)
					{
						Card[] spells = grp.ToArray();
						Card spell = spells[g.Random.Next(spells.Length)];
						g.OnRandomHappened(true);
						M.Recast(g, c, s, spell, true);
					}
				})
			});

			// [DED_515] Grey Sage Parrot - Battlecry: Repeat the last spell you've cast that costs (6) or more.
			cards["DED_515"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card spell = M.SpellsCast(c).LastOrDefault(card => card.Cost >= 6);
					if (spell != null)
						M.Recast(g, c, s, spell, false);
				})
			});

			// [VAC_519] Mistah Vistah - Mage Tourist. Battlecry: In 3 turns, replay every spell you've cast between now
			// and then. Replays: VAC_519t3 Scenic Vista counts the owner's turn starts; on the third it recasts, in order,
			// the spells cast since (random targets), and leaves. Engine: Scenic Vista is an Objective spell in the secret zone
			// (ObjectiveMechanics.Begin); its counter is an enchantment of the player.
			cards["VAC_519"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					ObjectiveMechanics.Begin(g, c, Cards.FromId("VAC_519t3"), 3);
					Enchantment vista = c.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == "VAC_519t3");
					if (vista != null)
						vista[VistaMark] = c.PlayHistory.Count;
				})
			});
			cards["VAC_519t3"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Enchantment vista))
							return;
						if (--vista[GameTag.TAG_SCRIPT_DATA_NUM_1] > 0)
							return;
						List<Card> spells = c.PlayHistory.Skip(vista[VistaMark])
							.Where(e => e.SourceCard.Type == CardType.SPELL).Select(e => e.SourceCard).ToList();
						vista.Remove();
						foreach (Card spell in spells)
							M.Recast(g, c, c.Hero, spell, false);
					})
				}
			});

			// [YOG_518] Meddlesome Servant - Battlecry: If you've cast 5 or more spells this game, draw 2 cards.
			cards["YOG_518"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.NumSpellsPlayedThisGame >= 5)
						new DrawTask(2).Process(g, c, s, t, st);
				})
			});
		}

		private static void GameCounters(IDictionary<string, CardDef> cards)
		{
			// [ONY_030] SI:7 Smuggler - Battlecry: Summon a random 1-Cost minion. (Upgraded for each other SI:7 card you
			// have played this game.)
			cards["ONY_030"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int cost = System.Math.Min(10, 1 + M.Si7Played((IPlayable)s));
					MinionPlayFixture.Summon(g, c, s, M.RandomMinionOfCost(g, cost));
				})
			});

			// [SW_417] SI:7 Assassin - Costs (1) less for each SI:7 card you've played this game. Combo: Destroy an enemy minion.
			cards["SW_417"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_FOR_COMBO, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power
			{
				Aura = new AdaptiveCostEffect(p => M.Si7Played(p)),
				ComboTask = new DestroyTask(EntityType.TARGET)
			});

			// [SW_411] SI:7 Informant - Battlecry: Gain +1/+1 for each other SI:7 card you've played this game.
			cards["SW_411"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int n = M.Si7Played((IPlayable)s);
					Card buff = Cards.FromId("SW_411e");
					for (int i = 0; i < n; i++)
						Generic.AddEnchantmentBlock(g, buff, (IPlayable)s, (IPlayable)s);
				})
			});
			cards["SW_411e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [CAP_003] SI:7 Supplier - Stealth. After this attacks, draw a card.
			cards["CAP_003"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new DrawTask(1)
				}
			});

			// [SW_413] SI:7 Operative - Rush. After this attacks a minion, gain Stealth.
			cards["SW_413"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					Condition = new SelfCondition(p => p.Game.CurrentEventData?.EventTarget is Minion),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Minion operative && operative.Zone?.Type == Zone.PLAY)
							operative.HasStealth = true;
					})
				}
			});

			// [SW_418] SI:7 Skulker - Stealth. Battlecry: The next card you draw costs (1) less.
			cards["SW_418"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("SW_418e2", EntityType.CONTROLLER)
			});
			cards["SW_418e2"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DRAW)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Enchantment spy) || !(t is IPlayable drawn) || drawn.Zone != c.HandZone)
							return;
						Generic.AddEnchantmentBlock(g, Cards.FromId("SW_418e"), spy, drawn);
						spy.Remove();
					})
				}
			});
			cards["SW_418e"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });

			// [TTN_954] Cultivation - Give your minions +2/+2. Costs (1) less for each Treant you've summoned this game.
			cards["TTN_954"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller[M.TreantsSummoned]),
				PowerTask = new AddEnchantmentTask("TTN_954e", EntityType.MINIONS)
			});
			cards["TTN_954e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [REV_838] Gigantotem - Costs (1) less for each Totem you've summoned this game.
			cards["REV_838"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.NumTotemSummonedThisGame)
			});

			// [WW_825] Fye, the Setting Sun - Rush, Lifesteal, Taunt. Costs (1) less for each Dragon you've summoned this game.
			cards["WW_825"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller[M.DragonsSummoned])
			});
		}

		private static void BattlecryMemory(IDictionary<string, CardDef> cards)
		{
			// [DED_509] Brilliant Macaw - Battlecry: Repeat the last Battlecry you played. A Macaw repeated by a later
			// Macaw repeats the Battlecry played before itself (the history index bounds the search).
			cards["DED_509"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int bound = c.PlayHistory.FindLastIndex(e => e.SourceId == s.Id);
					if (bound < 0)
						bound = c.PlayHistory.Count;
					for (int i = bound - 1; i >= 0; i--)
					{
						PlayHistoryEntry e = c.PlayHistory[i];
						if (e.SourceCard.Type != CardType.MINION || e.SourceCard[GameTag.BATTLECRY] == 0)
							continue;
						if (e.SourceCard.Id == "DED_509")
						{
							// The repeated Macaw looks before its own play.
							bound = i;
							continue;
						}
						M.RepeatBattlecry(g, c, (IPlayable)s, e.SourceCard);
						return;
					}
				})
			});

			// [SW_115] Bolner Hammerbeak - After you play a Battlecry minion, repeat the first Battlecry played this turn.
			cards["SW_115"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p.Card[GameTag.BATTLECRY] != 0),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						PlayHistoryEntry first = c.PlayHistory.FirstOrDefault(e => e.Turn == g.Turn &&
							e.SourceCard.Type == CardType.MINION && e.SourceCard[GameTag.BATTLECRY] != 0);
						if (first.SourceCard != null)
							M.RepeatBattlecry(g, c, (IPlayable)s, first.SourceCard);
					})
				}
			});
		}

		private static void StartingDeck(IDictionary<string, CardDef> cards)
		{
			// [CORE_REV_946] Steamcleaner - Battlecry: Destroy ALL cards in both players' decks that didn't start there.
			cards["CORE_REV_946"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Controller owner in new[] { c, c.Opponent })
						foreach (IPlayable card in owner.DeckZone.Where(M.DidNotStartInDeck).ToList())
							DeckMechanics.Destroy(owner, card);
				})
			});

			// [SW_065] Pandaren Importer - Battlecry: Discover a spell that didn't start in your deck.
			// Replays: the options are spells of the player's class (not in the starting deck by card id).
			cards["SW_065"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					HashSet<string> started = M.StartingDeckCardIds(c);
					MinionPlayFixture.Discover(card => card.Type == CardType.SPELL && !started.Contains(card.Id))
						.Process(g, c, s, t, st);
				})
			});

			// [TLC_364] Story of the Waygate - Reduce the Cost of cards in your hand that didn't start in your deck by (1).
			cards["TLC_364"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card discount = Cards.FromId("SW_418e");
					foreach (IPlayable card in c.HandZone.Where(M.DidNotStartInDeck).ToList())
						Generic.AddEnchantmentBlock(g, discount, (IPlayable)s, card);
				})
			});

			// [EDR_256] Dreamwarden - Taunt. Battlecry: If there is a card in your deck that didn't start there, draw it
			// and gain +2/+2.
			cards["EDR_256"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (DrawNotStarted(g, c, null) != null)
						Generic.AddEnchantmentBlock(g, Cards.FromId("EDR_256e"), (IPlayable)s, (IPlayable)s);
				})
			});
			cards["EDR_256e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [TTN_712] Sharp-Eyed Seeker - Battlecry: If there is a card in your deck that didn't start there, draw it.
			cards["TTN_712"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => DrawNotStarted(g, c, null))
			});

			// [JAIL_380] Smuggled Shovel - Deathrattle: Draw a spell that didn't start in your deck.
			cards["JAIL_380"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) => DrawNotStarted(g, c, card => card.Type == CardType.SPELL))
			});
		}

		/// <summary>Draws a random deck card that did not start the game there (null when there is none).</summary>
		private static IPlayable DrawNotStarted(Game g, Controller c, System.Func<Card, bool> filter)
		{
			List<IPlayable> pool = c.DeckZone.Where(p => M.DidNotStartInDeck(p) && (filter == null || filter(p.Card))).ToList();
			if (pool.Count == 0)
				return null;
			IPlayable card = pool[g.Random.Next(pool.Count)];
			g.OnRandomHappened(true);
			return Generic.Draw(c, card);
		}
	}
}
