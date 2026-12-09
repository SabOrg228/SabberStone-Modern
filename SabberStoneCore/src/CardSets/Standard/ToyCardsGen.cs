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
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class ToyCardsGen
	{
		private const int FrostSchool = 3;
		private const GameTag CrystalCoveTurn = (GameTag)125300;
		private const GameTag GiantDrawCount = (GameTag)125301;
		private const GameTag LabPatronTurn = (GameTag)125302;
		private const GameTag MusicianDamage = (GameTag)125303;
		private const GameTag SaplingRefresh = (GameTag)125304;
		private const GameTag EnforcerCopies = (GameTag)125305;
		private const GameTag GolemDecay = (GameTag)125306;

		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static IPlayable AddToHand(Controller controller, IEntity source, Card card)
		{
			if (card == null || controller.HandZone.IsFull)
				return null;
			IPlayable entity = Entity.FromCard(controller, card,
				new EntityData { { GameTag.DISPLAYED_CREATOR, source.Id } });
			Generic.AddHandPhase.Invoke(controller, entity);
			return entity;
		}

		private static Card RandomCard(Game game, Func<Card, bool> predicate) =>
			GoldwingMinionsCardsGen.RandomCard(game, predicate);

		private static Card RandomMinionOfCost(Game game, int cost, Func<Card, bool> predicate = null) =>
			BreakingOutMechanics.RandomMinionOfCost(game, cost, predicate);

		private static Minion Summon(Game game, Controller controller, IEntity source, Card card) =>
			BreakingOutMechanics.Summon(game, controller, source, card);

		private static void SetStats(Minion minion, int attack, int health)
		{
			Effects.SetAttack(attack).ApplyTo(minion);
			Effects.SetMaxHealth(health).ApplyTo(minion);
		}

		private static Card[] NativePool(Game game, Func<Card, bool> predicate) =>
			GoldwingMinionsCardsGen.FormatPool(game).Where(predicate).ToArray();

		private static Card RandomFrom(Game game, Card[] pool)
		{
			if (pool.Length == 0)
				return null;
			game.OnRandomHappened(pool.Length > 1);
			return pool[game.Random.Next(pool.Length)];
		}

		private static void DealRandomEnemy(Game game, Controller controller, IEntity source, int amount)
		{
			List<ICharacter> enemies = BreakingOutMechanics.Enemies(controller);
			if (enemies.Count == 0)
				return;
			game.OnRandomHappened(enemies.Count > 1);
			BreakingOutMechanics.Hit(source, enemies[game.Random.Next(enemies.Count)], amount, false);
		}

		internal static void OnCardDrawn(Controller controller, IPlayable drawn)
		{
			if (drawn != null)
				controller[GiantDrawCount]++;
		}

		private static void IncrementTrade(Game game, Controller controller, IEntity source, GameTag tag)
		{
			if (source is IPlayable playable && playable.Card.Tradeable)
				playable[tag]++;
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			LocationMechanics.Untargeted("TOY_359", "TOY_512");

			cards["TOY_355"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (!(target is Minion dead) || !dead.Card.IsRace(Race.BEAST) || controller.HandZone.IsFull)
							return;
						Card[] pool = NativePool(game, card => card.Type == CardType.MINION &&
							card.Rarity == Rarity.LEGENDARY && card.IsRace(Race.BEAST) &&
							card.Set != CardSet.WHIZBANGS_WORKSHOP);
						IPlayable added = AddToHand(controller, source, RandomFrom(game, pool));
						BreakingOutMechanics.ReduceCost(game, source, added, 2);
					})
				}
			});

			cards["TOY_357"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (!(source is Minion plush))
						return;
					foreach (Controller owner in new[] { controller, controller.Opponent })
					{
						foreach (Minion minion in owner.BoardZone.ToArray().Where(m => m != plush &&
							!m.Untouchable && m.AttackDamage < plush.AttackDamage))
						{
							owner.BoardZone.Remove(minion);
							if (!Generic.ShuffleIntoDeck(owner, plush, minion))
								owner.SetasideZone.Add(minion);
						}
					}
				})
			});

			cards["TOY_359"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					int count = 1 + controller.BoardZone.Count(m => m.Card.IsRace(Race.BEAST));
					for (int i = 0; i < count; i++)
						DealRandomEnemy(game, controller, source, 1);
				})
			});

			cards["TOY_388"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					IPlayable drawn = controller.DeckZone.FirstOrDefault(p => p.Card.Type == CardType.MINION);
					if (drawn == null || controller.HandZone.IsFull)
						return;
					int attack = drawn is Minion oldMinion ? oldMinion.AttackDamage : drawn.Card.ATK;
					int health = drawn is Minion oldCharacter ? oldCharacter.Health : drawn.Card.Health;
					int cost = drawn.Cost;
					Generic.Draw(controller, drawn);
					IPlayable inHand = controller.HandZone.FirstOrDefault(p => p.Id == drawn.Id);
					if (inHand == null)
						return;
					Card[] pool = NativePool(game, card => card.Type == CardType.MINION &&
						card.Rarity == Rarity.LEGENDARY);
					Card replacement = RandomFrom(game, pool);
					if (replacement == null)
						return;
					IPlayable transformed = Generic.ChangeEntityBlock(controller, inHand, replacement, true);
					transformed.Cost = cost;
					if (transformed is Minion minion)
						SetStats(minion, attack, health);
				})
			});

			cards["TOY_390"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
				{
					IPlayable[] spells = controller.HandZone.Where(p => p.Card.Type == CardType.SPELL).ToArray();
					game.OnRandomHappened(spells.Length > 2);
					foreach (IPlayable spell in spells.OrderBy(_ => game.Random.Next()).Take(2))
						Generic.AddEnchantmentBlock(game, Cards.FromId("TOY_390e"), (IPlayable)source, spell);
				})
			});
			cards["TOY_390e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.ReduceCost(1))
			});

			cards["TOY_506"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					foreach (Race race in new[] { Race.BEAST, Race.DRAGON, Race.ELEMENTAL, Race.MURLOC })
						Summon(game, controller, source, RandomMinionOfCost(game, 3, card => card.IsRace(race)));
				})
			});

			cards["TOY_509"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					int damage = source.Card[GameTag.TAG_SCRIPT_DATA_NUM_1] + source[MusicianDamage];
					foreach (Minion enemy in controller.Opponent.BoardZone.ToArray().Where(m => !m.Untouchable))
						BreakingOutMechanics.Hit(source, enemy, damage, false);
				}),
				Trigger = new Trigger(TriggerType.TRADE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
						IncrementTrade(game, controller, source, MusicianDamage))
				}
			});

			cards["TOY_512"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
					source[CrystalCoveTurn] = game.Turn),
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (source[CrystalCoveTurn] != game.Turn || !(target is Minion minion) ||
							minion.Zone != controller.BoardZone)
							return;
						SetStats(minion, 4, 4);
						source[CrystalCoveTurn] = 0;
					})
				}
			});

			cards["TOY_515"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (target is not Minion played || played.PlayedCost != 1 || controller.HandZone.IsFull)
							return;
						IPlayable copy = Generic.Copy(controller, source, played, Zone.HAND, copyNativeTags: true);
						if (copy.Zone == controller.HandZone)
							Generic.AddEnchantmentBlock(game, Cards.FromId("TOY_515e3"), (IPlayable)source, copy);
					})
				}
			});
			cards["TOY_515e3"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetCost(0))
			});

			cards["TOY_530"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller[GiantDrawCount])
			});

			cards["TOY_531"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (!(target is Spell spell))
							return;
						int cost = spell.PlayedManaCost;
						int slots = controller.BoardZone.MaxSize - controller.BoardZone.Count;
						for (int i = 0; i < slots; i++)
							Summon(game, controller, source, RandomMinionOfCost(game, cost));
					})
				}
			});

			cards["TOY_602"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					Minion highest = controller.HandZone.OfType<Minion>()
						.OrderByDescending(minion => minion.Cost).FirstOrDefault();
					if (highest == null || controller.BoardZone.IsFull)
						return;
					Minion summoned = controller.HandZone.Remove(highest) as Minion;
					if (summoned == null)
						return;
					Generic.SummonBlock.Invoke(game, summoned, -1, source);
					if (summoned.Zone == controller.BoardZone)
						BreakingOutMechanics.Hit(source, summoned, 5, false);
				})
			});

			cards["TOY_603"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (!(target is Minion mech) || !mech.IsRace(Race.MECHANICAL))
						return;
					IPlayable copy = Generic.Copy(controller, source, mech, Zone.PLAY, copyNativeTags: true);
					if (copy is Minion summoned && summoned.Zone == controller.BoardZone)
					{
						CataclysmMechanics.AttackRandomEnemy(game, controller, summoned);
						if (summoned.Zone == controller.BoardZone)
							summoned.Destroy();
					}
				})
			})
			{
				TargetingPredicate = target => target is Minion minion && minion.IsRace(Race.MECHANICAL)
			};

			cards["TOY_607"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					var candidates = controller.GraveyardZone.OfType<Minion>()
						.Where(minion => minion.IsRace(Race.MECHANICAL) && minion.Card.Cost >= 5)
						.Select(minion => minion.Card).Distinct().ToList();
					var summoned = new List<Minion>(2);
					for (int i = 0; i < 2 && candidates.Count > 0 && !controller.BoardZone.IsFull; i++)
					{
						Card card = StrangeEnergyMinionsCardsGen.RandomOf(game, candidates);
						candidates.Remove(card);
						Minion minion = Summon(game, controller, source, card);
						if (minion != null)
							summoned.Add(minion);
					}
					foreach (Minion minion in summoned.Where(minion => minion.Zone == controller.BoardZone))
						CataclysmMechanics.AttackRandomEnemy(game, controller, minion);
				})
			});

			cards["TOY_651"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ARMOR)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (source[LabPatronTurn] == game.Turn || controller.BoardZone.IsFull)
							return;
						source[LabPatronTurn] = game.Turn;
						Summon(game, controller, source, Cards.FromId("TOY_651"));
					})
				}
			});

			cards["TOY_802"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
					controller.UsedMana = Math.Max(0, controller.UsedMana -
						source.Card[GameTag.TAG_SCRIPT_DATA_NUM_1] - source[SaplingRefresh])),
				Trigger = new Trigger(TriggerType.TRADE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
						IncrementTrade(game, controller, source, SaplingRefresh))
				}
			});

			cards["TOY_807"] = new CardDef();

			cards["TOY_812"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
				{
					foreach (Func<Card, bool> predicate in new Func<Card, bool>[]
					{
						card => card.DivineShield,
						card => card.Rush,
						card => card.Taunt
					})
					{
						if (controller.BoardZone.IsFull)
							break;
						Card[] pool = controller.DeckZone.Where(card => card.Card.Type == CardType.MINION && predicate(card.Card))
							.Select(card => card.Card).ToArray();
						Card selected = RandomFrom(game, pool);
						IPlayable deckCard = controller.DeckZone.FirstOrDefault(card => card.Card == selected);
						if (deckCard == null)
							continue;
						Generic.RemoveFromZone(controller, deckCard);
						if (deckCard is Minion minion)
							Generic.SummonBlock.Invoke(game, minion, -1, source);
					}
				})
			});

			cards["TOY_814"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
				{
					string[] tokens = { "TOY_814t", "TOY_814t2", "TOY_814t3", "TOY_814t4", "TOY_814t5", "TOY_814t6", "TOY_814t7", "TOY_814t8" };
					for (int i = 0; i < 5 && !controller.BoardZone.IsFull; i++)
					{
						game.OnRandomHappened(tokens.Length > 1);
						Summon(game, controller, source, Cards.FromId(tokens[game.Random.Next(tokens.Length)]));
					}
				})
			});

			cards["TOY_821"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (target is Spell spell && spell.Card[GameTag.SPELL_SCHOOL] == FrostSchool)
							source[GameTag.REBORN] = 1;
					})
				}
			});

			cards["TOY_877"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					foreach (IPlayable minion in controller.HandZone.Concat(controller.DeckZone)
						.Concat(controller.BoardZone).Where(card => card.Card.Type == CardType.MINION).ToArray())
						Generic.AddEnchantmentBlock(game, Cards.FromId("TOY_877e1"), (IPlayable)source, minion);
				})
			});
			cards["TOY_877e1"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3))
			});

			cards["TOY_878"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.ENEMY,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (!(target is Minion enemy) || !(source is Minion contestant) || contestant.Zone != controller.BoardZone)
							return;
						IPlayable changed = Generic.ChangeEntityBlock(controller, contestant, enemy.Card, true);
						if (changed is Minion costume)
							SetStats(costume, 3, 4);
					})
				}
			});

			cards["TOY_880"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					int copies = source.Card[GameTag.TAG_SCRIPT_DATA_NUM_1] + source[EnforcerCopies];
					for (int i = 0; i < copies && !controller.BoardZone.IsFull; i++)
						Generic.Copy(controller, source, (IPlayable)source, Zone.PLAY, copyNativeTags: true);
				}),
				Trigger = new Trigger(TriggerType.TRADE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
						IncrementTrade(game, controller, source, EnforcerCopies))
				}
			});

			cards["TOY_891"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (controller.BoardZone.Any(card => card.Card.Type == CardType.LOCATION))
					{
						Generic.Draw(controller);
						Generic.Draw(controller);
					}
				})
			});

			cards["TOY_893"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (source is not Minion dead || controller.BoardZone.IsFull)
						return;
					int decay = dead[GolemDecay] + 1;
					if (dead.Card.Health <= decay)
						return;
					var copy = (Minion)Entity.FromCard(controller, dead.Card);
					copy[GolemDecay] = decay;
					Effects.Attack_N(-decay).ApplyTo(copy);
					Effects.Health_N(-decay).ApplyTo(copy);
					Generic.SummonBlock.Invoke(game, copy, Math.Min(dead.LastBoardPosition, controller.BoardZone.Count), source);
				})
			});

			cards["TOY_894"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (!(source is Minion frog) || !(target is Minion other) || frog == other)
						return;
					int attack = frog.AttackDamage;
					frog.AttackDamage = other.AttackDamage;
					other.AttackDamage = attack;
				})
			});
			cards["TOY_894e"] = new CardDef();

			cards["TOY_895"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (!(source is Minion crane) || !(target is Minion other) || crane == other)
						return;
					int health = crane.Health;
					crane.Health = other.Health;
					other.Health = health;
				})
			});
			cards["TOY_895e"] = new CardDef();

			cards["TOY_897"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (!(source is Minion dead) || controller.DeckZone.IsFull)
						return;
					var hydra = (Minion)Entity.FromCard(controller, dead.Card);
					Effects.SetAttack(dead.AttackDamage * 2).ApplyTo(hydra);
					Effects.SetMaxHealth(dead.BaseHealth * 2).ApplyTo(hydra);
					Generic.ShuffleIntoDeck(controller, source, hydra);
				})
			});

			cards["TOY_943"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (target is Playable played && played.WasOutcast)
							DealRandomEnemy(game, controller, source, 1);
					})
				}
			});

			cards["TOY_960"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					foreach (Card card in controller.PlayHistory.Select(entry => entry.SourceCard)
						.Where(card => card.Type == CardType.MINION && (card.ATK == 1 || card.Health == 1)))
						AddToHand(controller, source, card);
				})
			});

			foreach (string id in new[]
			{
				"TOY_355e2", "TOY_388e2", "TOY_388e3", "TOY_512e", "TOY_512e1", "TOY_878e", "TOY_814t", "TOY_814t2",
				"TOY_814t3", "TOY_814t4", "TOY_814t5", "TOY_814t6", "TOY_814t7", "TOY_814t8"
			})
				cards[id] = new CardDef();
		}
	}
}
