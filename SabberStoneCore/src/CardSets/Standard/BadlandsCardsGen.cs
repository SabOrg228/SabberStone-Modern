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

namespace SabberStoneCore.CardSets.Standard
{
	internal static class BadlandsCardsGen
	{
		private const int HolySpellSchool = 5;
		private const int FelSpellSchool = 7;
		private const GameTag FlintRepeatTurn = (GameTag)92820;
		private const GameTag FlintCreatorId = (GameTag)92822;
		private const GameTag GattlesnakeBullets = (GameTag)92821;

		private static readonly Dictionary<PlayReq, int> AnyCharacterTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static readonly Dictionary<PlayReq, int> EnemyMinionIfAvailable = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			AddFirst(cards);
			AddSecond(cards);
		}

		internal static void AddFirst(IDictionary<string, CardDef> cards)
		{
			cards["WW_080"] = new CardDef(AnyCharacterTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new HealTask(5, EntityType.TARGET),
					new DiscoverTask(DiscoverType.SPELL))
			});

			cards["WW_329"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion minion in c.HandZone.OfType<Minion>().Where(minion => minion.HasTaunt).ToArray())
						Generic.AddEnchantmentBlock(g, Cards.FromId("WW_329e"), (IPlayable)s, minion);
				})
			});

			cards["WW_335"] = new CardDef(new Power
			{
				PowerTask = new AddEnchantmentTask("WW_335e", EntityType.CONTROLLER)
			});
			SelfCondition holySpell = new SelfCondition(p => p.Card.Type == CardType.SPELL &&
				p.Card[GameTag.SPELL_SCHOOL] == HolySpellSchool);
			cards["WW_335e"] = NextCard(Effects.ReduceCost(2), holySpell);

			cards["WW_345"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 1; i <= 8; i++)
					{
						Card bandit = Cards.FromId("WW_345t" + i);
						if (c.HandZone.IsFull)
							GoldwingMinionsCardsGen.Summon(g, c, s, bandit);
						else
							GoldwingMinionsCardsGen.AddToHand(c, s, bandit);
					}
				})
			});

			cards["WW_347"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is Minion minion && minion.HasTaunt && s is IPlayable weapon &&
							ReferenceEquals(c.Hero.Weapon, weapon))
							Generic.AddEnchantmentBlock(g, Cards.FromId("WW_347e"), weapon, weapon);
					})
				}
			});
			cards["WW_347e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1))
			});

			cards["WW_349"] = new CardDef(new Power
			{
				PowerTask = new CustomTask(Brawl)
			});

			cards["WW_356"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (ExcavateMechanics.Total(c) >= 2)
						Generic.AddEnchantmentBlock(g, Cards.FromId("WW_356e"), (IPlayable)s, c);
				})
			});
			cards["WW_356e"] = new CardDef(new Power
			{
				Aura = NextCardAura(Effects.ReduceCost(7), new SelfCondition(p => true)),
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = RemoveEnchantmentTask.Task
				}
			});

			cards["WW_379"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => AddQuickdrawToHand(g, c, s))
			});
			cards["WW_379e"] = new CardDef();

			cards["WW_397"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion minion in c.BoardZone.Concat(c.Opponent.BoardZone)
						.Where(minion => !(minion is Location) && !minion.ToBeDestroyed && !minion.Untouchable &&
							!(minion.Controller == c && minion.IsRace(Race.ELEMENTAL))).ToArray())
						minion.TakeDamage((IPlayable)s, 2);
					g.DeathProcessingAndAuraUpdate();
				})
			});

			cards["WW_400"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int first = RollDie(g);
					int second = RollDie(g);
					ISimpleTask third = first == second ? CostDiscover(first, null) : null;
				CostDiscover(first, CostDiscover(second, third)).Process(g, c, s, t as IPlayable, st);
				})
			});

			cards["WW_407"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (s is IPlayable card && SunkenCardsGen.HasSpellCastWhileHeld(card))
						Generic.AddEnchantmentBlock(g, Cards.FromId("WW_407e"), card, c.Hero);
				})
			});
			cards["WW_407e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(3)) { IsOneTurnEffect = true }
			});

			cards["WW_409"] = new CardDef(AnyCharacterTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new DamageTask(2, EntityType.TARGET, true),
					new AddEnchantmentTask("WW_409e", EntityType.CONTROLLER),
					new AddEnchantmentTask("WW_409e2", EntityType.CONTROLLER),
					new AddEnchantmentTask("WW_409e3", EntityType.CONTROLLER))
			});
			cards["WW_409e"] = NextCard(Effects.ReduceCost(1), SelfCondition.IsRace(Race.NAGA));
			cards["WW_409e1"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.ReduceCost(1))
			});
			cards["WW_409e2"] = NextCard(Effects.ReduceCost(1),
				new SelfCondition(p => p.Card.Type == CardType.SPELL && p.Card[GameTag.SPELL_SCHOOL] == FelSpellSchool));
			cards["WW_409e3"] = NextCard(Effects.ReduceCost(1),
				new SelfCondition(p => p.Card.Type == CardType.WEAPON));
		}

		internal static void AddSecond(IDictionary<string, CardDef> cards)
		{
			cards["WW_413"] = new CardDef(EnemyMinionIfAvailable, new Power
			{
				TargetingCondition = new SelfCondition(p => ExcavateMechanics.Total(p.Controller) >= 2),
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (ExcavateMechanics.Total(c) >= 2 && t is Minion target && target.Controller == c.Opponent)
					{
						target.Destroy();
						g.DeathProcessingAndAuraUpdate();
					}
				})
			});

			cards["WW_416"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Rarity rarity in new[] { Rarity.EPIC, Rarity.RARE, Rarity.COMMON })
					{
						Card generated = GoldwingMinionsCardsGen.RandomCard(g, card =>
							card.Rarity == rarity && !Cards.IsClassOrNeutral(card, c.HeroClass));
						GoldwingMinionsCardsGen.AddToHand(c, s, generated);
					}
				})
			});

			ISimpleTask excavate = new CustomTask((g, c, s, t, st) =>
				ExcavateMechanics.Excavate(c, (IPlayable)s));
			cards["WW_417"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(excavate, MultiKeywordCardsGen.Quickdraw(excavate)),
				DeathrattleTask = excavate
			});

			cards["WW_421"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => ResurrectOgreGang(g, c, s))
			});

			cards["WW_431"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion source) || source.Zone != c.BoardZone)
							return;
						source[GattlesnakeBullets] += 2;
					})
				},
				DeathrattleTask = new CustomTask(FireGattlesnakeBullets)
			});

			cards["WW_431e"] = new CardDef();

			cards["WW_433"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!c.HandZone.Any(card => card != s && card.Cost == 3))
						return;
					Card minion = GoldwingMinionsCardsGen.RandomCard(g,
						card => card.Type == CardType.MINION && card.Cost == 3);
					GoldwingMinionsCardsGen.Summon(g, c, s, minion);
				})
			});

			cards["WW_437"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (ExcavateMechanics.Total(c) < 2)
						return;
					for (int i = 0; i < 6 && !c.BoardZone.IsFull; i++)
						GoldwingMinionsCardsGen.Summon(g, c, s, Cards.FromId("WW_437t"));
				})
			});

			cards["WW_811"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = StrangeEnergyMinionsCardsGen.DrawWhere(g, c,
						card => card.Card.Type == CardType.MINION);
					if (drawn != null && drawn.Zone == c.HandZone)
						Generic.AddEnchantmentBlock(g, Cards.FromId("WW_811e"), (IPlayable)s, drawn);
				})
			});
			cards["WW_811e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(1)),
				DeathrattleTask = new AddCardTo("WW_811", EntityType.HAND)
			});

			cards["WW_814"] = new CardDef(new Power
			{
				PowerTask = new CustomTask(SummonSpurfangBeast),
				DeathrattleTask = new CustomTask(SummonSpurfangBeast)
			});

		}

		private static CardDef NextCard(IEffect effect, SelfCondition condition) =>
			new CardDef(new Power { Aura = NextCardAura(effect, condition) });

		private static Aura NextCardAura(IEffect effect, SelfCondition condition) =>
			new Aura(AuraType.HAND, effect)
			{
				Condition = condition,
				RemoveOnOwnerActionOnly = true,
				RemoveTrigger = (TriggerType.PLAY_CARD, condition)
			};

		internal static void OnQuickdrawPlayed(Game g, Controller c, IPlayable played)
		{
			if (played == null || played[FlintRepeatTurn] <= 0)
				return;
			int turn = played[FlintRepeatTurn];
			int creatorId = played[FlintCreatorId];
			played[FlintRepeatTurn] = 0;
			played[FlintCreatorId] = 0;
			if (turn != g.Turn || c != played.Controller || c.HandZone.IsFull)
				return;

			IEntity creator = g.IdEntityDic.TryGetValue(creatorId, out IPlayable originalCreator) ? originalCreator : played;
			AddQuickdrawToHand(g, c, creator);
		}

		private static void Brawl(Game g, Controller c, IEntity s, IPlayable t, TaskStack st)
		{
			Minion[] board = c.BoardZone.Concat(c.Opponent.BoardZone)
				.Where(minion => !(minion is Location) && !minion.ToBeDestroyed).ToArray();
			if (board.Length < 2)
				return;

			Minion winner;
			if (ExcavateMechanics.Total(c) >= 2 && s is Minion brawler && board.Contains(brawler))
				winner = brawler;
			else
			{
				if (board.Length > 1)
					g.OnRandomHappened(true);
				winner = board[g.Random.Next(board.Length)];
			}

			foreach (Minion minion in board)
				if (minion != winner)
					minion.Destroy();
			g.DeathProcessingAndAuraUpdate();
		}

		private static int RollDie(Game g)
		{
			g.OnRandomHappened(true);
			return g.Random.Next(1, 7);
		}

		private static DiscoverTask CostDiscover(int cost, ISimpleTask afterDiscover) =>
			new DiscoverTask(CardType.INVALID, CardClass.INVALID,
				(GameTag.COST, RelaSign.EQ, cost), ChoiceAction.HAND, afterDiscover);

		private static void AddQuickdrawToHand(Game g, Controller c, IEntity source)
		{
			if (c.HandZone.IsFull)
				return;
			Card quickdraw = GoldwingMinionsCardsGen.RandomCard(g,
				card => card[GameTag.QUICKDRAW] == 1);
			if (quickdraw == null)
				return;

			IPlayable added = Entity.FromCard(c, quickdraw,
				new EntityData { { GameTag.DISPLAYED_CREATOR, source.Id } });
			Generic.AddHandPhase.Invoke(c, added);
			added[FlintRepeatTurn] = g.Turn;
			added[FlintCreatorId] = source.Id;
		}

		private static void ResurrectOgreGang(Game g, Controller c, IEntity source)
		{
			Minion[] ogres = c.GraveyardZone.OfType<Minion>()
				.Where(minion => minion.ToBeDestroyed && IsOgreGang(minion.Card)).ToArray();
			foreach (Minion corpse in ogres)
			{
				if (c.BoardZone.IsFull)
					break;
				Minion revived = (Minion)Entity.FromCard(c, corpse.Card);
				revived.HasWindfury = true;
				Generic.SummonBlock.Invoke(g, revived, -1, source);
			}
		}

		private static bool IsOgreGang(Card card) =>
			card.Id == "WW_418" || card.Id == "WW_419" || card.Id == "WW_420" ||
			card.Name == "Boulderfist Ogre";

		private static void FireGattlesnakeBullets(Game g, Controller c, IEntity s, IPlayable t, TaskStack st)
		{
			if (!(s is Minion source))
				return;
			int bullets = source[GattlesnakeBullets];
			for (int i = 0; i < bullets; i++)
			{
				if (c.Opponent.Hero.IsDead)
					return;
				ICharacter[] enemies = c.Opponent.BoardZone
					.Where(minion => !(minion is Location) && !minion.ToBeDestroyed && !minion.Untouchable)
					.Cast<ICharacter>().Append(c.Opponent.Hero).ToArray();
				if (enemies.Length == 0)
					return;
				if (enemies.Length > 1)
					g.OnRandomHappened(true);
				enemies[g.Random.Next(enemies.Length)].TakeDamage(source, 1);
				g.DeathProcessingAndAuraUpdate();
			}
		}

		private static void SummonSpurfangBeast(Game g, Controller c, IEntity s, IPlayable t, TaskStack st)
		{
			if (!(s is Minion spurfang))
				return;
			Card beast = GoldwingMinionsCardsGen.RandomCard(g,
				card => card.Type == CardType.MINION && card.IsRace(Race.BEAST) && card.Cost == spurfang.AttackDamage);
			GoldwingMinionsCardsGen.Summon(g, c, s, beast);
		}
	}
}
