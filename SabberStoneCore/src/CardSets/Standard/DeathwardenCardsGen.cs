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
using M69 = SabberStoneCore.CardSets.Standard.CardEventCounters;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;
using P63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Card effects based on observed play and printed card text. Engine-wide effects read the board through these hooks.
	/// </summary>
	internal static class DeathwardenCardsGen
	{
		/// <summary>Engine-only minion tag: hits a Divine Shield has absorbed under Toreth (EDR_258).</summary>
		internal const GameTag ShieldHits = (GameTag)98001;
		/// <summary>Engine-only weapon tag: Timber Tambourine improvements (ETC_388).</summary>
		internal const GameTag Ancients = (GameTag)98002;
		/// <summary>Engine-only game tag: the current death phase includes a dying Deathwarden (YOP_012).</summary>
		internal const GameTag WardenPhase = (GameTag)98003;

		private static readonly Dictionary<PlayReq, int> MinionTargetIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> CharacterTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyImpIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_TARGET_WITH_RACE, (int)Race.DEMON }
		};

		private static bool Active(Minion m) => !m.IsSilenced && !m.IsDead && !m.ToBeDestroyed && !m.Untouchable;

		private static int OnBoard(Controller c, string id) => c.BoardZone.Count(m => m.Card.Id == id && Active(m));

		private static int OnBoard(Controller c, string id, string id2) => OnBoard(c, id) + OnBoard(c, id2);

		// ------------------------------------------------------------------
		// Engine hooks
		// ------------------------------------------------------------------

		/// <summary>Deathwarden (YOP_012): no Deathrattle triggers while one is on either board.</summary>
		internal static bool DeathrattlesBlocked(Game g) => g[WardenPhase] > 0 ||
			g.Player1.BoardZone.Any(m => m.Card.Id == "YOP_012" && !m.IsSilenced) ||
			g.Player2.BoardZone.Any(m => m.Card.Id == "YOP_012" && !m.IsSilenced);

		/// <summary>Kayn Sunfury (BT_187, CORE_BT_187): all friendly attacks ignore Taunt.</summary>
		internal static bool IgnoresTaunt(Controller c) => OnBoard(c, "BT_187", "CORE_BT_187") > 0;

		/// <summary>Chrono-Lord Deios (TIME_064): the hero power triggers twice.</summary>
		internal static bool HeroPowerTwice(Controller c) => OnBoard(c, "TIME_064") > 0;

		/// <summary>
		/// Toreth the Unbreaking (EDR_258): a friendly Divine Shield takes three hits to break. Returns true when the shield
		/// absorbs the hit and stays (replays: DIVINE_SHIELD shows 3 under Toreth and drops one per hit).
		/// </summary>
		internal static bool ShieldHolds(Minion minion)
		{
			if (OnBoard(minion.Controller, "EDR_258") == 0)
			{
				minion[ShieldHits] = 0;
				return false;
			}
			int hits = minion[ShieldHits] + 1;
			if (hits >= 3)
			{
				minion[ShieldHits] = 0;
				return false;
			}
			minion[ShieldHits] = hits;
			return true;
		}

		/// <summary>Cannoneers fire one shot plus one per Captain Crowley (CAP_106).</summary>
		internal static int CannoneerShots(Controller c) => 1 + OnBoard(c, "CAP_106");

		/// <summary>Arachnathid (JAIL_459): friendly minions on the board are Poisonous.</summary>
		internal static bool ArachnathidPoison(Minion m) =>
			m.Zone?.Type == Zone.PLAY && OnBoard(m.Controller, "JAIL_459") > 0;

		/// <summary>
		/// Board-dependent costs in hand: Customs Enforcer (VAC_440), Concierge (VAC_463), Tae'thelan Bloodwatcher (WW_430),
		/// Naralex (EDR_844), Murmur (GDB_448). Additive changes go first, then the SET effects.
		/// </summary>
		internal static int Cost(IPlayable p, int cost)
		{
			if (p.Zone?.Type != Zone.HAND || p is HeroPower)
				return cost;
			Controller c = p.Controller;
			int enforcers = OnBoard(c.Opponent, "VAC_440");
			if (enforcers > 0 && M69.DidNotStartInDeck(p))
				cost += 2 * enforcers;
			int concierges = OnBoard(c, "VAC_463");
			if (concierges > 0 && OtherClass(c, p.Card))
				cost = Math.Max(0, cost - concierges);
			for (int i = OnBoard(c, "WW_430"); i > 0 && cost > 1 && M69.DidNotStartInDeck(p); i--)
				cost = Math.Max(1, cost - 4);
			if (p.Card.Type == CardType.MINION)
			{
				if (OnBoard(c, "EDR_844") > 0 && p.Card.IsRace(Race.DRAGON) && !PlayedDragonThisTurn(c))
					cost = 1;
				if (OnBoard(c, "GDB_448") > 0 && p.Card[GameTag.BATTLECRY] > 0)
					cost = 1;
			}
			return cost;
		}

		private static bool OtherClass(Controller c, Card card) =>
			card.Class != CardClass.NEUTRAL && !Cards.IsClassOrNeutral(card, c.HeroClass);

		private static bool PlayedDragonThisTurn(Controller c) =>
			c.PlayHistory.Any(e => e.Turn == c.Game.Turn && e.SourceController == c.PlayerId &&
				e.SourceCard.Type == CardType.MINION && e.SourceCard.IsRace(Race.DRAGON));

		// ------------------------------------------------------------------
		// Cards
		// ------------------------------------------------------------------

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			AddSimple(cards);
			AddAuras(cards);
			AddWeapons(cards);
			AddSecrets(cards);
			AddDiscover(cards);
		}

		private static void AddSimple(IDictionary<string, CardDef> cards)
		{
			// [BT_142] Shadowhoof Slayer - Battlecry: Give your hero +1 Attack this turn.
			cards["BT_142"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("BT_142e", EntityType.HERO) });
			cards["BT_142e"] = new CardDef(new Power { Enchant = Enchants.Enchants.GetAutoEnchantFromText("BT_142e") });

			// [SW_093] Stormwind Freebooter - Battlecry: Give your hero +2 Attack this turn.
			cards["SW_093"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("SW_093e", EntityType.HERO) });
			cards["SW_093e"] = new CardDef(new Power { Enchant = Enchants.Enchants.GetAutoEnchantFromText("SW_093e") });

			// [AV_704] Humongous Owl - Deathrattle: Deal 8 damage to a random enemy.
			cards["AV_704"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(new RandomTask(1, EntityType.ENEMIES), new DamageTask(8, EntityType.STACK))
			});

			// [DMF_103] Mask of C'Thun - Deal 10 damage randomly split among all enemies. (Immune to Spell Damage.)
			cards["DMF_103"] = new CardDef(new Power
			{
				PowerTask = new EnqueueTask(10, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1), false)
			});

			// [SCH_606] Partner Assignment - Add a random 2-Cost and 3-Cost Beast to your hand.
			cards["SCH_606"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (int cost in new[] { 2, 3 })
						P63.AddToHand(c, s, P63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == cost && p.IsRace(Race.BEAST)));
				})
			});

			// [TTN_700] Containment Unit - Magnetic. Deathrattle: Summon a random 8-Cost minion.
			cards["TTN_700"] = new CardDef(new Power
			{
				PowerTask = new MagneticTask(),
				DeathrattleTask = ComplexTask.SummonRandomMinion(GameTag.COST, 8)
			});
			cards["TTN_700e1"] = new CardDef(new Power
			{
				Enchant = Enchants.Enchants.GetAutoEnchantFromText("TTN_700e1"),
				DeathrattleTask = ComplexTask.SummonRandomMinion(GameTag.COST, 8)
			});

			// [ETC_110] Cover Artist - Battlecry: Transform into a 3/3 copy of a minion.
			cards["ETC_110"] = new CardDef(MinionTargetIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion) || !(s is Minion self) || self.Zone?.Type != Zone.PLAY)
						return;
					new TransformCopyTask().Process(g, c, s, t, st);
					if (g.IdEntityDic[self.Id] is Minion copy && copy.Zone?.Type == Zone.PLAY)
						Generic.AddEnchantmentBlock(g, Cards.FromId("ETC_110e"), copy, copy);
				})
			});
			cards["ETC_110e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(3)) });

			// [MAW_000] Imp-oster - Battlecry: Choose a friendly Imp. Transform into a copy of it.
			cards["MAW_000"] = new CardDef(FriendlyImpIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion imp && imp.Card[(GameTag)1965] > 0) // Imp tag of the frozen build, as KeywordContinuationCardsGen
						new TransformCopyTask().Process(g, c, s, t, st);
				})
			});

			// [CAP_106] Captain Crowley - Your Cannoneers fire an additional shot. Battlecry: Summon two 1/1 Cannoneers.
			cards["CAP_106"] = new CardDef(new Power { PowerTask = new SummonTask("CAP_107t", 2, SummonSide.RIGHT) });
			cards["CAP_106e"] = new CardDef();

			// [TIME_064] Chrono-Lord Deios - Your Battlecries, Deathrattles, Hero Power, and end of turn effects trigger
			// twice. The hero power is read by HeroPower.cs (HeroPowerTwice).
			cards["TIME_064"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.CONTROLLER,
					new Effect(GameTag.EXTRA_BATTLECRIES_BASE, EffectOperator.ADD, 1),
					new Effect(GameTag.EXTRA_DEATHRATTLES_BASE, EffectOperator.ADD, 1),
					new Effect(GameTag.EXTRA_END_TURN_EFFECT, EffectOperator.ADD, 1))
			});
			cards["TIME_064e"] = new CardDef();

			// [YOP_012] Deathwarden - Deathrattles can't trigger. Read by Game.GraveYard and the weapon/location deaths.
			cards["YOP_012"] = new CardDef();
			cards["YOP_012e"] = new CardDef();

			// [EDR_258] Toreth the Unbreaking - Divine Shield, Taunt. Your Divine Shields take three hits to break.
			cards["EDR_258"] = new CardDef();

			// [BT_187], [CORE_BT_187] Kayn Sunfury - Charge. All friendly attacks ignore Taunt.
			cards["BT_187"] = new CardDef();
			cards["CORE_BT_187"] = new CardDef();

			// [TLC_228] Bralma Searstone - Your Elementals deal 1 extra damage (AstralAutomatonCardsGen.ModifyDamage).
			cards["TLC_228"] = new CardDef();

			// [GDB_448] Murmur - Your Battlecry minions cost (1), but immediately die after being played.
			cards["GDB_448"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is Minion played && played != s && played.Card[GameTag.BATTLECRY] > 0 && played.Zone?.Type == Zone.PLAY)
							played.Destroy();
					})
				}
			});
			cards["GDB_448e"] = new CardDef();

			// [TLC_241] Ido of the Threshfleet - While this is alive, you get a 2-Cost Holy spell that gives a minion +2/+2
			// and Divine Shield. Replays: the spell is given when Ido enters play (AURA trigger), stays in hand after it
			// is cast while Ido lives, and leaves the hand when Ido leaves play.
			cards["TLC_241"] = new CardDef(new Power
			{
				Trigger = new MultiTrigger(
					new Trigger(TriggerType.ZONE)
					{
						TriggerSource = TriggerSource.SELF,
						SingleTask = new CustomTask((g, c, s, t, st) => EnsureIdoSpell(c, s))
					},
					new Trigger(TriggerType.DEATH)
					{
						TriggerSource = TriggerSource.SELF,
						SingleTask = new CustomTask((g, c, s, t, st) => OnIdoLeft(c, s))
					})
			});
			cards["TLC_241t"] = new CardDef(MinionTargetIfAvailableTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion m)
					{
						Generic.AddEnchantmentBlock(g, Cards.FromId("TLC_241e"), (IPlayable)s, m);
						m.HasDivineShield = true;
					}
					if (OnBoard(c, "TLC_241") > 0)
						IdoReturn(c, s);
				})
			});
			cards["TLC_241e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });
			cards["TLC_241e2"] = new CardDef();
		}

		private static readonly Dictionary<PlayReq, int> MinionTargetIfAvailableTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		/// <summary>Ido gives its spell when it enters play; called from the board hook and at turn start.</summary>
		internal static void EnsureIdoSpell(Controller c, IEntity source)
		{
			if (c.HandZone.Any(p => p.Card.Id == "TLC_241t") || c.HandZone.IsFull)
				return;
			P63.AddToHand(c, source, Cards.FromId("TLC_241t"));
		}

		private static void IdoReturn(Controller c, IEntity spell)
		{
			if (c.HandZone.IsFull)
				return;
			P63.AddToHand(c, spell, Cards.FromId("TLC_241t"));
		}

		/// <summary>Ido left play: its spells leave the hand.</summary>
		internal static void OnIdoLeft(Controller c, IEntity ido)
		{
			if (c.BoardZone.Any(m => m != ido && m.Card.Id == "TLC_241" && Active(m)))
				return;
			foreach (IPlayable spell in c.HandZone.Where(p => p.Card.Id == "TLC_241t").ToList())
				Generic.RemoveFromZone(c, spell);
		}

		private static void AddAuras(IDictionary<string, CardDef> cards)
		{
			// [REV_837] Muck Plumber - ALL minions cost (2) more.
			cards["REV_837"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HANDS, Effects.AddCost(2)) { Condition = SelfCondition.IsMinion }
			});
			cards["REV_837e"] = new CardDef();

			// [JAIL_890] Captive Nathrezim - Prepare, Taunt. ALL minions cost (2) more.
			cards["JAIL_890"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HANDS, Effects.AddCost(2)) { Condition = SelfCondition.IsMinion }
			});
			cards["JAIL_890e"] = new CardDef();

			// [JAIL_459] Arachnathid - Rush. All friendly minions are Poisonous.
			// AuraEffects has no Poisonous slot, so Minion.Poisonous asks ArachnathidPoison().
			cards["JAIL_459"] = new CardDef();
			cards["JAIL_459e"] = new CardDef();

			// [CATA_898] Scaled Lancer - All enemy minions have Taunt.
			cards["CATA_898"] = new CardDef(new Power { Aura = new Aura(AuraType.OP_BOARD, Effects.TauntEff) });
			cards["CATA_898e"] = new CardDef();

			// Costs read by Cost(): Customs Enforcer, Concierge, Tae'thelan Bloodwatcher, Naralex.
			cards["VAC_440"] = new CardDef();
			cards["VAC_463"] = new CardDef();
			cards["WW_430"] = new CardDef();
			cards["WW_430e"] = new CardDef();
			cards["EDR_844"] = new CardDef();
		}

		private static void AddWeapons(IDictionary<string, CardDef> cards)
		{
			// [SCH_301] Rune Dagger - After your hero attacks, gain Spell Damage +1 this turn.
			cards["SCH_301"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new AddEnchantmentTask("SCH_301e", EntityType.HERO)
				}
			});
			cards["SCH_301e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1)) { IsOneTurnEffect = true }
			});

			// [VAC_921] Volley Maul - After your hero attacks, get a 1-Cost Sunscreen that gives +1/+2.
			cards["VAC_921"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new AddCardTo("VAC_917t", EntityType.HAND)
				}
			});

			// [BT_430] Warglaives of Azzinoth - After attacking a minion, your hero may attack again.
			cards["BT_430"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (g.CurrentEventData?.EventTarget is Minion && c.Hero.NumAttacksThisTurn > 0)
						{
							c.Hero.NumAttacksThisTurn--;
							c.Hero.IsExhausted = false;
						}
					})
				}
			});

			// [ETC_388] Timber Tambourine - Deathrattle: Summon 1 5/5 Ancient. (Play cards that cost (5) or more while
			// equipped to improve!)
			cards["ETC_388"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					TriggerActivation = TriggerActivation.PLAY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is IPlayable played && played != s && played.Card.Cost >= 5 && s is Weapon w)
							w[Ancients]++;
					})
				},
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					int count = 1 + ((s as IPlayable)?[Ancients] ?? 0);
					new SummonTask("ETC_387bt", count, SummonSide.DEFAULT).Process(g, c, s, t, st);
				})
			});
		}

		private static void AddSecrets(IDictionary<string, CardDef> cards)
		{
			// [BT_203] Pack Tactics - Secret: When a friendly minion is attacked, summon a 3/3 copy.
			cards["BT_203"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					Condition = SelfCondition.IsProposedDefender(CardType.MINION),
					SingleTask = ComplexTask.Secret(new CustomTask((g, c, s, t, st) =>
					{
						if (!(g.IdEntityDic[g.ProposedDefender] is Minion defender) || defender.Controller != c)
							return;
						Minion copy = M85.Summon(g, c, s, defender.Card);
						if (copy != null)
							Generic.AddEnchantmentBlock(g, Cards.FromId("BT_203e"), (IPlayable)s, copy);
					}))
				}
			});
			cards["BT_203e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(3)) });

			// [CS3_016] Reckoning - Secret: After an enemy minion deals 3 or more damage, destroy it.
			cards["CS3_016"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEAL_DAMAGE)
				{
					TriggerSource = TriggerSource.OP_MINIONS,
					Condition = new SelfCondition(p => p.Game.CurrentEventData?.EventNumber >= 3),
					SingleTask = ComplexTask.Secret(new CustomTask((g, c, s, t, st) =>
					{
						if (g.CurrentEventData?.EventSource is Minion dealer && dealer.Zone?.Type == Zone.PLAY)
							dealer.Destroy();
					}))
				}
			});

			// [JAM_003] Hidden Meaning - Secret: When your opponent ends their turn with no Mana, summon a random 3-Cost
			// minion.
			cards["JAM_003"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					EitherTurn = true,
					Condition = new SelfCondition(p => p.Game.CurrentPlayer == p.Controller.Opponent &&
						p.Controller.Opponent.RemainingMana == 0),
					SingleTask = ComplexTask.Secret(ComplexTask.SummonRandomMinion(GameTag.COST, 3))
				}
			});

			// [MIS_105] Bargain Bin - Secret: After your opponent plays a minion, spell, or weapon, draw a card of the
			// other 2 types.
			cards["MIS_105"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.ENEMY,
					Condition = new SelfCondition(p => p.Card.Type == CardType.MINION || p.Card.Type == CardType.SPELL ||
						p.Card.Type == CardType.WEAPON),
					SingleTask = ComplexTask.Secret(new CustomTask((g, c, s, t, st) =>
					{
						CardType played = (t as IPlayable)?.Card.Type ?? CardType.INVALID;
						foreach (CardType type in new[] { CardType.MINION, CardType.SPELL, CardType.WEAPON })
						{
							if (type == played)
								continue;
							IPlayable[] deck = c.DeckZone.Where(p => p.Card.Type == type).ToArray();
							if (deck.Length == 0)
								continue;
							g.OnRandomHappened(deck.Length > 1);
							Generic.Draw(c, deck[g.Random.Next(deck.Length)]);
						}
					}))
				}
			});

			// [NX2_013] ZOMBEEEES!!! - Secret: After your opponent plays a minion, summon four 1/1 Zombees to attack it.
			cards["NX2_013"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.ENEMY,
					SingleTask = ComplexTask.Secret(new CustomTask((g, c, s, t, st) =>
					{
						if (!(t is Minion victim))
							return;
						var bees = new List<Minion>();
						for (int i = 0; i < 4; i++)
						{
							Minion bee = M85.Summon(g, c, s, Cards.FromId("NX2_013t"));
							if (bee != null)
								bees.Add(bee);
						}
						foreach (Minion bee in bees)
						{
							if (!M85.Alive(victim) || victim.Zone?.Type != Zone.PLAY || !M85.Alive(bee))
								break;
							EventMetaData outer = g.CurrentEventData;
							Generic.AttackBlock.Invoke(c, bee, victim, true, false);
							c.NumOptionsPlayedThisTurn--;
							g.CurrentEventData = outer;
						}
					}))
				}
			});

			// [TIME_620] Untimely Death - Secret: When a friendly minion dies the turn after being played, resummon it.
			cards["TIME_620"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p is Minion m && m.Controller.PlayHistory.Any(e =>
						e.SourceId == m.Id && e.Turn == m.Game.Turn - 1)),
					SingleTask = ComplexTask.Secret(new CustomTask((g, c, s, t, st) =>
					{
						if (t is Minion dead)
							M85.Summon(g, c, s, dead.Card);
					}))
				}
			});

			// [WW_422] Azerite Vein - Secret: When the enemy plays a card on the turn that it entered their hand, get a copy
			// that costs (0).
			cards["WW_422"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.PLAY_CARD)
				{
					TriggerSource = TriggerSource.ENEMY,
					Condition = new SelfCondition(p => ((Playable)p).EnteredHandTurn == p.Game.Turn),
					SingleTask = ComplexTask.Secret(new CustomTask((g, c, s, t, st) =>
					{
						if (!(t is IPlayable played) || c.HandZone.IsFull)
							return;
						IPlayable copy = Entity.FromCard(c, played.Card);
						copy[GameTag.DISPLAYED_CREATOR] = s.Id;
						Generic.AddHandPhase.Invoke(c, copy);
						copy.Cost = 0;
					}))
				}
			});

			// [YOP_017] Shenanigans - Secret: When your opponent draws their second card in a turn, transform it into a
			// Banana.
			cards["YOP_017"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DRAW)
				{
					TriggerSource = TriggerSource.ENEMY,
					Condition = new SelfCondition(p => p.Controller.NumCardsDrawnThisTurn == 2),
					SingleTask = ComplexTask.Secret(new CustomTask((g, c, s, t, st) =>
					{
						if (t is IPlayable drawn && drawn.Zone?.Type == Zone.HAND)
							Generic.ChangeEntityBlock(drawn.Controller, drawn, Cards.FromId("EX1_014t"), false);
					}))
				}
			});

			// [DMF_236] Oh My Yogg! - Secret: When your opponent casts a spell, they instead cast a random one of the same
			// Cost. The countered spell is replaced by a random spell of its cost cast at random targets.
			cards["DMF_236"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.CAST_SPELL)
				{
					TriggerSource = TriggerSource.ENEMY,
					FastExecution = true,
					SingleTask = ComplexTask.Secret(new CustomTask((g, c, s, t, st) =>
					{
						if (!(t is Spell spell))
							return;
						spell[GameTag.CANT_PLAY] = 1;
						Trigger.InvalidateAll(g);
						Card random = P63.RandomCard(g, p => p.Type == CardType.SPELL && p.Cost == spell.Cost &&
							!p.IsSecret && p.Id != "DMF_236");
						if (random != null)
							M69.Recast(g, spell.Controller, spell, random, false);
					}))
				}
			});
		}

		private static void AddDiscover(IDictionary<string, CardDef> cards)
		{
			// [CORE_CATA_009] Death's Advance - Freeze a character. Discover a spell.
			cards["CORE_CATA_009"] = new CardDef(CharacterTarget, new Power
			{
				PowerTask = ComplexTask.Create(ComplexTask.Freeze(EntityType.TARGET), P63.Discover(p => p.Type == CardType.SPELL))
			});

			// [RLK_066], [CORE_RLK_066] Hematurge - Battlecry: Spend a Corpse to Discover a Blood Rune card.
			// Replays: three Death Knight cards with a Blood rune (TIME_615, JAIL_446, BE_325).
			var hematurge = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.TrySpendCorpses(1))
						P63.Discover(p => p[GameTag.COST_BLOOD] > 0, only: CardClass.DEATHKNIGHT).Process(g, c, s, t, st);
				})
			});
			cards["RLK_066"] = hematurge;
			cards["CORE_RLK_066"] = hematurge;

			// [JAIL_319] The Skeleton Key - Discover a spell, or refresh your options (20% chance to take 5 damage each
			// refresh!). Replays: three spells of any class plus JAIL_319t in every set of options.
			cards["JAIL_319"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) => SkeletonKey(g, c, s)) });
			cards["JAIL_319t"] = new CardDef();

			// [GDB_133] Pocket Dimension - Discover a spell. Repeat until you see one for the second time.
			cards["GDB_133"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => PocketDimension(g, c, s, new HashSet<string>()))
			});
		}

		private static void SkeletonKey(Game g, Controller c, IEntity source)
		{
			Card[] spells = EmeraldDreamMechanics.DiscoverChoices(g, c, p => p.Type == CardType.SPELL, anyClass: true);
			if (spells.Length == 0)
				return;
			Card[] options = spells.Append(Cards.FromId("JAIL_319t")).ToArray();
			Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, options,
				new CustomTask((g2, c2, s2, t2, st2) =>
				{
					if (!(t2 is IPlayable picked) || picked.Card.Id != "JAIL_319t")
						return;
					Generic.RemoveFromZone(c2, picked);
					g2.OnRandomHappened(true);
					if (g2.Random.Next(5) == 0)
						M85.Hit(s2, c2.Hero, 5, false);
					SkeletonKey(g2, c2, s2);
				}));
		}

		private static void PocketDimension(Game g, Controller c, IEntity source, HashSet<string> seen)
		{
			Card[] spells = EmeraldDreamMechanics.DiscoverChoices(g, c, p => p.Type == CardType.SPELL);
			if (spells.Length == 0)
				return;
			bool repeat = spells.All(p => !seen.Contains(p.Id));
			foreach (Card p in spells)
				seen.Add(p.Id);
			Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, spells,
				repeat && !c.HandZone.IsFull
					? new CustomTask((g2, c2, s2, t2, st2) => PocketDimension(g2, c2, s2, seen))
					: null);
		}
	}
}
