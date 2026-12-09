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
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.Loader;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// effects group.  The cards in this file are all wired through
	/// CardDef powers/triggers; the public tests exercise them through Options and
	/// Game.Process rather than invoking a task directly.
	/// </summary>
	internal static class EffectsCardsGen
	{
		// Card set-local state.  These values intentionally stay outside the shared
		// GameTag enum; the engine already permits extension tags on entities.
		internal const GameTag DrinkNext = (GameTag)90210;
		internal const GameTag BottleAmount = (GameTag)90211;
		internal const GameTag OmenAttacks = (GameTag)90212;
		internal const GameTag DiscoCount = (GameTag)90213;
		internal const GameTag ElementalStreak = (GameTag)90214;
		internal const GameTag FrogCount = (GameTag)90215;
		internal const GameTag RockDuel = (GameTag)90216;
		internal const GameTag CurseTurn = (GameTag)90217;
		// EDR_494 stores each eaten card in its own EDR_494e enchantment's
		// CapturedCard field.  Do not encode an unbounded list in custom tags:
		// adjacent local tags belong to unrelated effects.
		internal const GameTag SunscreenTurn = (GameTag)90219;
		internal const GameTag TendrilBonus = (GameTag)90220;
		internal const GameTag Shots = (GameTag)90221;
		internal const GameTag OnlyMinionsUntil = (GameTag)90222;
		internal const GameTag CorpseCost = (GameTag)90223;
		internal const GameTag JoustFirst = (GameTag)90224;
        internal const GameTag PermanentBattlecries=(GameTag)90225;
		internal static bool CostsCorpses(IPlayable p) =>
			p.Card.Id == "TLC_436" || p.Card.Id == SecondHeroPowerCardsGen.VampyrsKiss ||
			SpaceSpaceCardsGen.CostsCorpses(p);
		internal static bool CanPlay(IPlayable p) =>
			(!CostsCorpses(p) || CataclysmSpecialCardsGen.CostsOpponentHealth(p) || p.Controller.Corpses >= p.Cost) &&
			(p.Controller[OnlyMinionsUntil] == 0 || p.Controller[OnlyMinionsUntil] != p.Game.Turn || p.Card.Type == CardType.MINION) &&
			CataclysmMechanics.CanPlay(p);
		internal static void OnTurnEnd(Controller c)
		{
			c[ElementalStreak] = c.NumElementalsPlayedThisTurn > 0 ? c[ElementalStreak] + 1 : 0;
			foreach(IPlayable p in c.HandZone.Where(p=>p[CurseTurn]>0).ToArray()) Generic.DiscardBlock(c,p);
		}
		internal static Card AuraObjective() => new Card("VAC_922_objective", -90219, new[] {
			new Tag(GameTag.CARDNAME,CardTextCatalog.Get("VAC_922", "CARDNAME", "XML255")), new Tag(GameTag.CARDTYPE,(int)CardType.ENCHANTMENT),
			new Tag(GameTag.CLASS,(int)CardClass.PALADIN), new Tag(GameTag.CARD_SET,(int)CardSet.ISLAND_VACATION)
		},new Dictionary<PlayReq,int>(),new string[0],new Tag[0]);

		private static readonly string[] DrinkRoots =
		{
			"VAC_323", "VAC_338", "VAC_404", "VAC_520", "VAC_916", "VAC_951"
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			AddDrinks(cards);
			AddBottleSpells(cards);
			AddManaAndImprove(cards);
			AddDeckConditions(cards);
			AddSingles(cards);
		}

		private static Dictionary<PlayReq, int> TargetMinion(bool enemy = false, bool friendly = false,
			bool damaged = false)
		{
			var req = new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 }
			};
			if (enemy) req[PlayReq.REQ_ENEMY_TARGET] = 0;
			if (friendly) req[PlayReq.REQ_FRIENDLY_TARGET] = 0;
			if (damaged) req[PlayReq.REQ_DAMAGED_TARGET] = 0;
			return req;
		}

		private static Dictionary<PlayReq, int> TargetCharacter(bool enemy = false, bool friendly = false)
		{
			var req = new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } };
			if (enemy) req[PlayReq.REQ_ENEMY_TARGET] = 0;
			if (friendly) req[PlayReq.REQ_FRIENDLY_TARGET] = 0;
			return req;
		}

		private static CardDef MinionTarget(ISimpleTask task, bool enemy = false, bool friendly = false,
			bool damaged = false) => new CardDef(TargetMinion(enemy, friendly, damaged), new Power { PowerTask = task });

		private static CardDef CharacterTarget(ISimpleTask task, bool enemy = false, bool friendly = false) =>
			new CardDef(TargetCharacter(enemy, friendly), new Power { PowerTask = task });

		private static void AddDrinks(IDictionary<string, CardDef> cards)
		{
			// Three-use drink spells are separate entities in the client.  Each use
			// replaces the card by the next token in the chain, so the token's own
			// PowerTask must perform the same effect and then advance the chain.
			DrinkChain(cards, "VAC_323", "VAC_323t", "VAC_323t2", DrinkDamageAll(1));
			DrinkChain(cards, "VAC_338", "VAC_338t", "VAC_338t2", DrinkHandBuff());
			DrinkChain(cards, "VAC_404", "VAC_404t1", "VAC_404t2", DrinkNightshade());
			DrinkChain(cards, "VAC_520", "VAC_520t", "VAC_520t2", DrinkSplitDamage());
			DrinkChain(cards, "VAC_916", "VAC_916t2", "VAC_916t3", DrinkDivineShield());
			DrinkChain(cards, "VAC_951", "VAC_951t", "VAC_951t2", DrinkHealth());

			cards["VAC_461"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] pool = DrinkRoots.Select(Cards.FromId).Where(card => card != null).ToArray();
					if (pool.Length == 0) return;
					g.OnRandomHappened(true);
					AddToHand(c, pool[g.Random.Next(pool.Length)], s);
				})
			});

			// Drink entities that can be created by the random Drink pool but are not
			// part of the assigned collectible set still need real Powers: a random
			// Drink must never create a silent vanilla spell.
			cards["VAC_338e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) });
		}

		private static void DrinkChain(IDictionary<string, CardDef> cards, string root, string middle,
			string last, ISimpleTask effect)
		{
			cards[root] = DrinkCardDef(root, effect, middle);
			cards[middle] = DrinkCardDef(middle, effect, last);
			cards[last] = DrinkCardDef(last, effect, null);
		}

		private static Dictionary<PlayReq, int> DrinkRequirements(string id)
		{
			// VAC_338 is a hand-targeting effect: the native client presents a
			// minion-in-hand choice, not a board target.  The other drinks have their
			// ordinary character/minion target requirements.
			if (id.StartsWith("VAC_338", StringComparison.Ordinal))
				return new Dictionary<PlayReq, int>();
			if (id.StartsWith("VAC_404", StringComparison.Ordinal) || id.StartsWith("VAC_951", StringComparison.Ordinal))
				return TargetMinion();
			if (id.StartsWith("VAC_916", StringComparison.Ordinal))
				return TargetCharacter();
			return new Dictionary<PlayReq, int>();
		}

		private static ISimpleTask ChainDrink(ISimpleTask effect, string next)
		{
			return new CustomTask((g, c, s, t, st) =>
			{
				if (!string.IsNullOrEmpty(next)) AddToHand(c, Cards.FromId(next), s);
				effect.Process(g, c, s, t, st);
			});
		}

		private static CardDef DrinkCardDef(string id, ISimpleTask effect, string next)
		{
			Dictionary<PlayReq, int> req = DrinkRequirements(id);
			return new CardDef(req, new Power { PowerTask = ChainDrink(effect, next) });
		}

		private static ISimpleTask DrinkDamageAll(int damage) => new CustomTask((g, c, s, t, st) =>
		{
			foreach (ICharacter enemy in c.Opponent.BoardZone.GetAll().Cast<ICharacter>().Concat(new[] { c.Opponent.Hero }).ToArray())
				Generic.DamageCharFunc((IPlayable)s, enemy, damage, true);
		});

		private static ISimpleTask DrinkHandBuff() => new CustomTask((g, c, s, t, st) =>
		{
			CoreMechanics.ChooseEntities(c,s,c.HandZone.OfType<Minion>(),new CustomTask((g2,c2,s2,t2,st2)=> {
				if(t2 is Minion selected && selected.Zone==c2.HandZone)
					Generic.AddEnchantmentBlock(g2,Cards.FromId("VAC_338e"),(IPlayable)s2,selected);
			}));
		});

		private static ISimpleTask DrinkNightshade() => new CustomTask((g, c, s, t, st) =>
		{
			if (t is ICharacter target)
				Generic.DamageCharFunc((IPlayable)s, target, 2, true);
			Generic.DamageCharFunc((IPlayable)s,c.Hero,2,true);
		});

		private static ISimpleTask DrinkSplitDamage() => new CustomTask((g, c, s, t, st) =>
		{
			int amount=Generic.SpellDamageAmount((Spell)s,2);
			for (int i = 0; i < amount; i++)
			{
				Minion[] pool=c.Opponent.BoardZone.GetAll().Where(m=>!m.Untouchable && !m.IsDead).ToArray();
				if(pool.Length==0) break;
				g.OnRandomHappened(true);
				Generic.DamageCharFunc((IPlayable)s, pool[g.Random.Next(pool.Length)], 1, false);
			}
		});

		private static ISimpleTask DrinkDivineShield() => new CustomTask((g, c, s, t, st) =>
		{
			if (t is Minion minion) minion.HasDivineShield = true;
			else if(t is Hero hero) hero[GameTag.DIVINE_SHIELD]=1;
		});

		private static ISimpleTask DrinkHealth() => new CustomTask((g, c, s, t, st) =>
		{
			if (!(t is ICharacter target)) return;
			Generic.DamageCharFunc((IPlayable)s, target, 3, true);
		});

		private static void AddBottleSpells(IDictionary<string, CardDef> cards)
		{
			cards["WW_395"] = MinionOrHeroTarget(new CustomTask((g, c, s, t, st) => RestoreAndBottle(g, c, s, t, 8, "WW_395t")), damaged: true);
			cards["WW_395t"] = MinionOrHeroTarget(new CustomTask((g, c, s, t, st) =>
			{
				if (!(t is ICharacter target)) return;
				int amount = s[BottleAmount];
				if (amount > 0) target.TakeHeal((IPlayable)s, amount);
			}), damaged: true);

			cards["WW_052"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				int summonable = Math.Min(10, 7 - c.BoardZone.Count);
				for (int i = 0; i < summonable; i++) Summon(c, "WW_052t", s);
				int excess = 10 - summonable;
				if (excess > 0) AddBottle(c, "WW_052t2", excess, s);
			}) });
			cards["WW_052t"] = new CardDef();
			cards["WW_052t2"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				int amount = Math.Max(0, s[BottleAmount]);
				for (int i = 0; i < amount; i++) Summon(c, "WW_052t", s);
			}) });

			cards["WW_393"] = MinionTarget(new CustomTask((g, c, s, t, st) =>
			{
				if (!(t is Minion target)) return;
				int amount=Generic.SpellDamageAmount((Spell)s,10);
				int assigned=Math.Min(amount,Math.Max(0,target.Health));
				target.TakeDamage((IPlayable)s,assigned);
				int excess = amount-assigned;
				if (excess > 0) AddBottle(c, "WW_393t", excess, s);
			}), enemy: true);
			cards["WW_393t"] = MinionTarget(new CustomTask((g, c, s, t, st) =>
			{
				if (t is Minion target) Generic.DamageCharFunc((IPlayable)s, target, Math.Max(0, s[BottleAmount]), false);
			}), enemy: true);
		}

		private static CardDef MinionOrHeroTarget(ISimpleTask task, bool damaged = false) =>
			new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_DAMAGED_TARGET, 0 }
			}, new Power { PowerTask = task });

		private static void RestoreAndBottle(Game g, Controller c, IEntity source, IPlayable target, int amount, string bottle)
		{
			if (!(target is ICharacter character)) return;
			int excess = Math.Max(0, amount - character.Damage);
			character.TakeHeal((IPlayable)source, amount);
			if (excess > 0) AddBottle(c, bottle, excess, source);
		}

		private static void AddBottle(Controller c, string id, int amount, IEntity source)
		{
			if (c.HandZone.IsFull) return;
			IPlayable bottle = Entity.FromCard(c, Cards.FromId(id));
			bottle[BottleAmount] = amount;
			bottle[GameTag.TAG_SCRIPT_DATA_NUM_1] = amount;
			bottle[GameTag.DISPLAYED_CREATOR] = source.Id;
			Generic.AddHandPhase(c, bottle);
		}

		private static void AddManaAndImprove(IDictionary<string, CardDef> cards)
		{
			cards["WW_826"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				if (c.HandZone.Any(p => p.Card.IsRace(Race.DRAGON)))
					c.UsedMana = Math.Max(0, c.UsedMana - 4);
			}) });

			cards["JAM_025"] = MinionTarget(new CustomTask((g, c, s, t, st) => FunnelCake(c, s, t)));
			cards["GDB_883"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				Card[] pool = Cards.FormatTypeCards(g.FormatType).Where(card => card.Type == CardType.MINION && card.Cost == 2).ToArray();
				for (int i = 0; i < 2 && !c.BoardZone.IsFull && pool.Length > 0; i++)
				{
					g.OnRandomHappened(true);
					Summon(c, pool[g.Random.Next(pool.Length)].Id, s);
				}
				c.UsedMana = Math.Max(0, c.UsedMana - 2);
			}) });

			cards["EDR_483"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Generic.ChangeManaCrystal(c,-1,false);
					Generic.AddEnchantmentBlock(g, Cards.FromId("EDR_483e"), (IPlayable)s, c,2);
				})
			});
			cards["EDR_483e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Enchantment delayed) || --delayed[GameTag.TAG_SCRIPT_DATA_NUM_1] > 0) return;
						new ManaCrystalFullTask(2).Process(g, c, delayed, t, st);
						delayed.Remove();
					})
				}
			});

			cards["EDR_421"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) => { s[OmenAttacks]++; s[GameTag.TAG_SCRIPT_DATA_NUM_1]=1+s[OmenAttacks]; })
				},
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					int damage = 1+s[OmenAttacks];
					foreach (ICharacter enemy in c.Opponent.BoardZone.GetAll().Cast<ICharacter>().Concat(new[] { c.Opponent.Hero }).ToArray())
						Generic.DamageCharFunc((IPlayable)s, enemy, damage, false);
				})
			});

			cards["EDR_940"] = new CardDef(new Power { Trigger = new Trigger(TriggerType.TURN_END)
			{
				SingleTask = new CustomTask((g, c, s, t, st) =>
				{
					int wisps = c.BoardZone.Count(m => m.Card.Id == "EDR_940t" || m.Card.Name == "Wisp");
					c.Hero.Armor += 1 + wisps;
				})
			} });

			cards["ETC_317"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (c.Hero.Weapon?.Card.Id == "ETC_317") c.Hero.Weapon[DiscoCount]++;
					})
				},
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion[] pool = c.BoardZone.GetAll().Where(m => m != s && !m.ToBeDestroyed).ToArray();
					if (pool.Length == 0) return;
					g.OnRandomHappened(true);
					Minion target = pool[g.Random.Next(pool.Length)];
					int bonus = 1 + Math.Max(0, s[DiscoCount]);
					Effects.Attack_N(bonus).ApplyTo(target);
					Effects.Health_N(bonus).ApplyTo(target);
				})
			});
			cards["ETC_317e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			cards["YOG_514"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => CastTendrilSpell(g, c, s))
			});

			cards["WW_026"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				int streak = c[ElementalStreak];
				if(c.PlayHistory.Any(p=>p.Turn==g.Turn && p.SourceId!=s.Id && IsElemental(p.SourceCard))) streak++;
				foreach (ICharacter enemy in c.Opponent.BoardZone.GetAll().Cast<ICharacter>().Concat(new[] { c.Opponent.Hero }).ToArray())
					Generic.DamageCharFunc((IPlayable)s, enemy, 1 + streak, false);
			}) });
		}

		private static void FunnelCake(Controller c, IEntity source, IPlayable target)
		{
			if (!(target is Minion minion)) return;
			foreach (Minion neighbour in minion.Controller.BoardZone.GetAll().Where(m => !m.Untouchable && Math.Abs(m.ZonePosition - minion.ZonePosition) <= 1).ToArray())
			{
				bool overhealed = 3 > neighbour.Damage;
				neighbour.TakeHeal((IPlayable)source, 3);
				if (overhealed) c.UsedMana = Math.Max(0, c.UsedMana - 1);
			}
		}

		private static void CastTendrilSpell(Game g, Controller c, IEntity source)
		{
			int maxCost = Math.Min(10,1 + c[TendrilBonus]);
			c[TendrilBonus]++;
			Card[] pool = Cards.FormatTypeCards(g.FormatType)
				.Where(card => card.Type == CardType.SPELL && !card.IsQuest && card.Implemented &&
					!card.HideStat && card.Cost == maxCost)
				.ToArray();
			if (pool.Length == 0) return;

			g.OnRandomHappened(true);
			Spell spell = Entity.FromCard(c, pool[g.Random.Next(pool.Length)]) as Spell;
			if (spell == null) return;
			ICharacter target = spell.GetRandomValidTarget();
			if (spell.Card.MustHaveTargetToPlay && target == null)
			{
				c.GraveyardZone.Add(spell);
				return;
			}
			if (spell.IsSecret && c.SecretZone.IsFull)
			{
				c.GraveyardZone.Add(spell);
				return;
			}
			g.TaskQueue.StartEvent();
			Generic.CastSpell.Invoke(c, g, spell, target, spell.Card.ChooseOne ? g.Random.Next(1, 3) : -1);
			g.DeathProcessingAndAuraUpdate();
			g.TaskQueue.EndEvent();
			while (c.Choice != null)
			{
				Generic.ChoicePick.Invoke(c, g, c.Choice.Choices.Choose(g.Random));
				g.DeathProcessingAndAuraUpdate();
			}
		}


		private static bool IsElemental(Card card) => card.IsRace(Race.ELEMENTAL) || card.Id == "WW_026";

		private static void AddDeckConditions(IDictionary<string, CardDef> cards)
		{
			cards["DEEP_020"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				if (IsSingleton(c)) c[PermanentBattlecries] = 1;
			}) });

			cards["DEEP_020e"] = new CardDef();

			cards["WW_010"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				if (IsSingleton(c)) new WeaponTask("WW_010t").Process(g, c, s, t, st);
			}) });
			cards["WW_010t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						int n = ++s[FrogCount];
						Minion frog = Summon(c, "WW_010hexfrog", s);
						if (frog != null)
						{
							Effects.SetAttack(n).ApplyTo(frog);
							Effects.SetMaxHealth(n).ApplyTo(frog);
							frog.HasTaunt = true;
						}
					})
				}
			});
			cards["WW_010hexfrog"] = new CardDef();
		}

		private static bool IsSingleton(Controller c)
		{
			return !c.DeckCards.GroupBy(p => p.Id).Any(group => group.Skip(1).Any());
		}

		private static bool IsPlayableInOwnHand(IPlayable p)
		{
			Controller owner = p.Controller;
			if (p.Card.HideStat || !p.Card.IsPlayableByCardReq(owner)) return false;
			if (p is Minion && owner.BoardZone.IsFull) return false;
			if (p.CostsHealth) return p.Cost < owner.Hero.Health;
			return owner.BaseMana >= p.Cost;
		}

		private static void AddSingles(IDictionary<string, CardDef> cards)
		{
			cards["JAM_037"] = new CardDef(new Power { PowerTask = MultiKeywordCardsGen.Finale(new CustomTask((g,c,s,t,st)=> {
                IPlayable duel=AddToHand(c,Cards.FromId("JAM_037t"),s);
                if(duel!=null) duel[GameTag.TAG_SCRIPT_DATA_NUM_1]=8;
            })) });
            cards["JAM_037t"]=new CardDef(new Dictionary<PlayReq,int>{{PlayReq.REQ_LITERALLY_UNPLAYABLE,0}},new Power {
                Trigger=new Trigger(TriggerType.TURN_END) { TriggerActivation=TriggerActivation.HAND,
                    SingleTask=new CustomTask((g,c,s,t,st)=> {
                        IPlayable duel=(IPlayable)s;
                        if(duel.Zone!=c.HandZone) return;
                        int amount=duel[GameTag.TAG_SCRIPT_DATA_NUM_1];
                        duel.Zone.Remove(duel);
                        if(c.RemainingMana>0) { c.Hero.TakeDamage(duel,amount); c.GraveyardZone.Add(duel); }
                        else {
                            duel[GameTag.TAG_SCRIPT_DATA_NUM_1]=amount+2;
                            duel.Controller=c.Opponent;
                            Generic.AddHandPhase(c.Opponent,duel);
                        }
                    }) }
            });

			// TLC_436's five-corpse price is paid by the shared play-cost hook.  There
			// is no battlecry payload to run here; keeping this CardDef empty prevents
			// the card from silently deleting an arbitrary first graveyard entry.
			cards["TLC_436"] = new CardDef();

			cards["ETC_316"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				CoreMechanics.ChooseEntities(c, s,
					c.Opponent.BoardZone.Where(m => !m.Untouchable),
					new CustomTask((g1, c1, s1, t1, st1) =>
					{
						if (!(t1 is Minion first)) return;
						s1[JoustFirst] = first.Id;
						CoreMechanics.ChooseEntities(c1, s1,
							c1.Opponent.BoardZone.Where(m => m != first && !m.Untouchable),
							new CustomTask((g2, c2, s2, t2, st2) =>
								Fight(c2, s2, s2[JoustFirst], t2)));
					}) );
			}) });

			cards["BE_EVENT_100"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				DrawMinion(g, c, s);
				DrawMinion(g, c, s);
				c.UsedMana = Math.Max(0, c.UsedMana - 5);
				c[OnlyMinionsUntil] = g.Turn;
			}) });
			cards["BE_EVENT_100e"] = new CardDef();

			cards["JAIL_030"] = new CardDef(new Power { Trigger = new Trigger(TriggerType.AFTER_ATTACK)
			{
				TriggerSource = TriggerSource.SELF,
				Condition = SelfCondition.IsNotDead,
				SingleTask = ComplexTask.Create(new DrawTask(1), new MoveToSetaside(EntityType.SOURCE))
			} });

			cards["YOD_027"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				IPlayable[] pool = c.Opponent.HandZone.Where(p => IsPlayableInOwnHand(p) &&
					p.Card.Type != CardType.ENCHANTMENT).ToArray();
				if (pool.Length == 0) return;
				IPlayable selected = pool[g.Random.Next(pool.Length)];
				selected[CurseTurn] = g.Turn;
			}) });
			// CurseTurn is consumed by the shared one-turn curse hook.  A synthetic
			// enchantment trigger would run in the wrong event context for a card still
			// sitting in the opponent's hand, so this token is deliberately inert.
			cards["YOD_027e"] = new CardDef(new Power { Enchant = new Enchant() });

            cards["EDR_494"]=new CardDef(new Power { Trigger=new Trigger(TriggerType.TURN_END) {
                SingleTask=new CustomTask((g,c,s,t,st)=>EatDeckMinion(c,s)) } });
            cards["EDR_494e"]=new CardDef(new Power { DeathrattleTask=new CustomTask((g,c,s,t,st)=> {
                if(t is Enchantment eaten && eaten.CapturedCard!=null) AddToHand(c,eaten.CapturedCard,s);
            }) });

            cards["VAC_922"]=new CardDef(new Power { PowerTask=new CustomTask((g,c,s,t,st)=>
                Generic.AddEnchantmentBlock(g,Cards.FromId("VAC_922_objective"),(IPlayable)s,c,3)) });
            cards["VAC_922_objective"]=new CardDef(new Power { Trigger=new Trigger(TriggerType.TURN_END) {
                SingleTask=new CustomTask((g,c,s,t,st)=> {
                    AddToHand(c,Cards.FromId("VAC_917t"),s);
                    if(--s[GameTag.TAG_SCRIPT_DATA_NUM_1]==0) ((Enchantment)s).Remove();
                }) } });
            cards["VAC_917t"]=MinionTarget(new AddEnchantmentTask("VAC_917e",EntityType.TARGET));
            cards["VAC_917e"]=new CardDef(new Power { Enchant=new Enchant(Effects.Attack_N(1),Effects.Health_N(2)) });

			cards["JAIL_470"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				for(int i=0;i<1+s[Shots];i++) { Shoot(g,c,s,1); g.DeathProcessingAndAuraUpdate(); }
			}), Trigger = new Trigger(TriggerType.PLAY_CARD)
			{
				TriggerActivation = TriggerActivation.HAND_OR_DECK,
				TriggerSource = TriggerSource.FRIENDLY,
				SingleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is IPlayable owner && t is IPlayable played &&
						((Playable)played).PlayedManaCost == 2)
						owner[Shots]++;
				})
			} });
			cards["AV_405"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => ReplayOtherClassCards(g, c, s))
			});
		}

		private static void ReplayOtherClassCards(Game g, Controller c, IEntity source)
		{
            // DiscountFixture: Stash never replays Stash; for a non-Rogue it would replay itself without end.
            var pool=c.PlayHistory.Where(p=>p.SourceCard.Class!=c.HeroClass && p.SourceCard.Class!=CardClass.NEUTRAL
                && p.SourceCard.Id!="AV_405").ToList();
            var cards=new List<PlayHistoryEntry>();
            while(pool.Count>0 && cards.Count<5) { int k=g.Random.Next(pool.Count); cards.Add(pool[k]); pool.RemoveAt(k); }

			foreach (PlayHistoryEntry history in cards)
			{
				if (history.SourceCard.Type == CardType.MINION)
				{
					if (c.BoardZone.IsFull) continue;
					Minion minion = Entity.FromCard(c, history.SourceCard) as Minion;
					if (minion != null) Generic.SummonBlock.Invoke(g, minion, -1, source);
					g.DeathProcessingAndAuraUpdate();
					continue;
				}
				if (history.SourceCard.Type == CardType.WEAPON)
				{
					Weapon weapon = Entity.FromCard(c, history.SourceCard) as Weapon;
					if (weapon != null)
					{
						weapon.Card.Power?.Aura?.Activate(weapon);
						weapon.Card.Power?.Trigger?.Activate(weapon);
						c.Hero.AddWeapon(weapon);
					}
					continue;
				}
                if(history.SourceCard.Type==CardType.HERO) {
                    Generic.PlayHero(c,g,(Hero)Entity.FromCard(c,history.SourceCard),null,0); continue;
                }
                if(history.SourceCard.Type==CardType.LOCATION) {
                    if(!c.BoardZone.IsFull) Generic.PlayLocation(c,g,(Location)Entity.FromCard(c,history.SourceCard),null,-1);
                    continue;
                }
				Spell spell = Entity.FromCard(c, history.SourceCard) as Spell;
				if (spell == null) continue;
				ICharacter target = spell.GetRandomValidTarget();
				if (history.SourceCard.MustHaveTargetToPlay && target == null) continue;
				Generic.CastSpell.Invoke(c, g, spell, target,
					history.SourceCard.ChooseOne ? g.Random.Next(1,3) : -1);
				g.DeathProcessingAndAuraUpdate();
                while(c.Choice!=null) { Generic.ChoicePick(c,g,c.Choice.Choices[g.Random.Next(c.Choice.Choices.Count)]); g.ProcessTasks(); }
			}
		}

		private static void DrawMinion(Game g, Controller c, IEntity source)
		{
			IPlayable card = c.DeckZone.FirstOrDefault(p => p.Card.Type == CardType.MINION);
			if (card != null) Generic.Draw(c, card);
		}

		private static void Fight(Controller c, IEntity source, int firstId, IPlayable target)
		{
			if (!(target is Minion second) || !c.Game.IdEntityDic.TryGetValue(firstId, out IPlayable firstPlayable) || !(firstPlayable is Minion first)) return;
			if (first.Zone != c.Opponent.BoardZone || second.Zone != c.Opponent.BoardZone) return;
            Generic.AttackBlock(first.Controller,first,second,true,false);
            c.Game.DeathProcessingAndAuraUpdate();
            foreach(Minion dead in new[]{first,second}) if(dead.Zone==dead.Controller.GraveyardZone)
                Generic.Copy(c,source,dead,Zone.HAND);

		}

		private static void EatDeckMinion(Controller c, IEntity source)
		{
			if (!(source is Minion ancient)) return;
			IPlayable[] pool=c.DeckZone.Where(p=>p is Minion).ToArray();
            IPlayable prey=pool.Length==0?null:pool[c.Game.Random.Next(pool.Length)];
			if (prey == null) return;
			int attack = ((Minion)prey).AttackDamage;
			int health = ((Minion)prey).Health;
			Generic.AddEnchantmentBlock(c.Game, Cards.FromId("EDR_494e"), ancient, ancient, entityId: prey.Id);
			Effects.Attack_N(attack).ApplyTo(ancient);
			Effects.Health_N(health).ApplyTo(ancient);
			c.DeckZone.Remove(prey);
			c.SetasideZone.Add(prey);
		}

		private static void Shoot(Game g, Controller c, IEntity source, int damage)
		{
			ICharacter[] pool = c.Opponent.BoardZone.Cast<ICharacter>().Concat(new[] { c.Opponent.Hero })
				.Where(ch => !ch.IsDead && (ch is Hero || !((Minion)ch).Untouchable)).ToArray();
			if (pool.Length == 0) return;
			g.OnRandomHappened(true);
			Generic.DamageCharFunc((IPlayable)source, pool[g.Random.Next(pool.Length)], damage, false);
		}

		private static Minion Summon(Controller c, string id, IEntity source)
		{
			if (c.BoardZone.IsFull) return null;
			Minion minion = Entity.FromCard(c, Cards.FromId(id)) as Minion;
			if (minion == null) return null;
			Generic.SummonBlock(c.Game, minion, -1, source);
			return minion;
		}

		private static IPlayable AddToHand(Controller c, Card card, IEntity source)
		{
			if (card == null || c.HandZone.IsFull) return null;
			IPlayable playable = Entity.FromCard(c, card);
			playable[GameTag.DISPLAYED_CREATOR] = source.Id;
			Generic.AddHandPhase(c, playable);
			return playable;
		}
	}
}
