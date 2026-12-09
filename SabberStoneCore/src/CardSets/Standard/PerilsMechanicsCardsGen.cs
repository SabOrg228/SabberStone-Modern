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
using BoardEffects = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class PerilsMechanicsCardsGen
	{
		private const GameTag LocationUses = (GameTag)92601;
		private const GameTag OwnTurnHeroDamageEvents = (GameTag)92602;
		private const GameTag EruptionBonus = (GameTag)92603;
		private const GameTag LifeguardPending = (GameTag)92604;
		private const GameTag SancAzelReadyTurn = (GameTag)92605;
		private const GameTag SancAzelAttack = (GameTag)92606;

		private static readonly AttackTask ForcedAttack = new AttackTask(EntityType.SOURCE, EntityType.TARGET);
		private static readonly ArmorTask HousekeeperArmor = new ArmorTask(3);

		internal static void OnHeroDamaged(Controller controller)
		{
			if (controller == controller.Game.CurrentPlayer)
				controller[OwnTurnHeroDamageEvents]++;
		}

		internal static void OnLocationUsed(Location location)
		{
			Controller controller = location.Controller;
			Game game = controller.Game;
			controller[LocationUses]++;
			foreach (Minion minion in BoardEffects.Row(controller))
				if (minion.Card.Id == "VAC_956" && !minion.IsSilenced && !minion.Untouchable && !minion.ToBeDestroyed)
					HousekeeperArmor.Process(game, controller, minion, null);
		}

		internal static void GrantSpellLifesteal(Spell spell)
		{
			if (spell.Controller[LifeguardPending] == 0)
				return;
			spell.Controller.NativeTags.Remove(LifeguardPending);
			spell.HasLifeSteal = true;
		}

		internal static bool ClimbingHookKeepsDurability(Weapon weapon) => weapon.Card.Id == "VAC_932" &&
			weapon.Controller.BoardZone.Any(m => !(m is Location) && !m.ToBeDestroyed && !m.Untouchable && m.AttackDamage >= 5);

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["VAC_321"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 5 && !c.DeckZone.IsFull; i++)
						Generic.ShuffleIntoDeck(c, s, Entity.FromCard(c, Cards.FromId("VAC_321t"), creator: s));
				}),
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) => c[EruptionBonus]++)
				}
			});
			cards["VAC_321t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					new DamageTask(1 + c[EruptionBonus], EntityType.ENEMIES, true).Process(g, c, s, t, st)),
				TopdeckTask = new CustomTask((g, c, s, t, st) =>
				{
					var eruption = (Spell)s;
					if (eruption.Zone == c.SetasideZone)
						c.SetasideZone.Remove(eruption);
					Generic.CastSpell(c, g, eruption, null, 0);
					g.DeathProcessingAndAuraUpdate();
					if (!c.Hero.ToBeDestroyed && !c.Opponent.Hero.ToBeDestroyed)
						Generic.Draw(c);
				})
			});
			cards["VAC_324"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion minion) || minion.Zone != minion.Controller.BoardZone || minion.ToBeDestroyed)
						return;
					int cost = minion.Card.Cost;
					int targetCost = cost >= 11 ? cost : cost + 1;
					Card replacement = Pools.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == targetCost);
					if (replacement == null)
						return;
					IPlayable transformed = Generic.ChangeEntityBlock(minion.Controller, minion, replacement, true);
					if (!c.BoardZone.IsFull && transformed.Zone == transformed.Controller.BoardZone)
						Generic.Copy(c, s, transformed, Zone.PLAY);
				})
			});
			cards["VAC_410"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var birds = new List<Minion>(2);
					for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
					{
						var bird = (Minion)Entity.FromCard(c, Cards.FromId("VAC_410t"), creator: s);
						birds.Add(bird);
						Generic.SummonBlock.Invoke(g, bird, -1, s);
					}
					foreach (Minion bird in birds)
					{
						if (!(t is ICharacter target) || target.ToBeDestroyed ||
							!(target is Hero) && target.Zone != target.Controller.BoardZone)
							break;
						if (bird.Zone == c.BoardZone && !bird.ToBeDestroyed)
							ForcedAttack.Process(g, c, bird, t);
					}
				})
			});
			cards["VAC_410t"] = new CardDef();
			cards["VAC_418"] = new CardDef(new Power { Aura = new AdaptiveCostEffect(p => p.Controller[OwnTurnHeroDamageEvents]) });
			cards["VAC_439"] = new CardDef(new Power { Aura = new AdaptiveCostEffect(p => 2 * p.Controller[LocationUses]) });
			DefineCarress(cards);
			cards["VAC_919"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => c[LifeguardPending] = 1)
			});
			cards["VAC_923"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion minion) || minion.Zone != c.BoardZone || minion.ToBeDestroyed)
							return;
						int attack = minion.AttackDamage;
						int health = minion.Health;
						int readyTurn = minion[SancAzelReadyTurn];
						var location = (Location)Generic.ChangeEntityBlock(c, minion, Cards.FromId("VAC_923t"), true);
						location[SancAzelAttack] = attack;
						location[GameTag.DURABILITY] = health;
						location.ReadyTurn = readyTurn;
					})
				}
			});
			LocationMechanics.Targets("VAC_923t", (location, target) => location.Controller == target.Controller);
			cards["VAC_923t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Location location) || !(t is Minion minion) || location.Zone != c.BoardZone)
						return;
					int attack = location[SancAzelAttack];
					int health = location.Durability - 1;
					Generic.AddEnchantmentBlock(g, Cards.FromId("VAC_923e2"), location, minion, attack, 1);
					var returned = (Minion)Generic.ChangeEntityBlock(c, location, Cards.FromId("VAC_923"), true);
					returned.NativeTags.Remove(GameTag.TAG_SCRIPT_DATA_NUM_1);
					returned.NativeTags.Remove(SancAzelAttack);
					returned.NativeTags.Remove(GameTag.DURABILITY);
					returned[SancAzelReadyTurn] = g.Turn + LocationMechanics.CooldownTurns;
					returned.AttackDamage = attack;
					returned.Health = health;
					returned.Damage = 0;
					returned.NumAttacksThisTurn = 0;
					if (health <= 0)
						returned.ToBeDestroyed = true;
				})
			});
			cards["VAC_923e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(0), Effects.Rush) { UseScriptTag = true }
			});
			cards["VAC_926"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
					{
						Minion minion = BoardEffects.RandomOf(g, c.DeckZone.OfType<Minion>().Where(m => !(m is Location)).ToArray());
						if (minion == null)
							break;
						c.DeckZone.Remove(minion);
						BoardEffects.Enchant(g, s, minion, "VAC_926e");
						Generic.SummonBlock.Invoke(g, minion, -1, s);
					}
				})
			});
			cards["VAC_926e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Rush),
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var enchantment = (Enchantment)s;
						if (!(enchantment.Target is Minion minion) || minion.Zone != c.BoardZone ||
							minion.ToBeDestroyed || c.DeckZone.IsFull)
							return;
						IPlayable creator = enchantment.Creator;
						c.BoardZone.Remove(minion);
						if (minion.AppliedEnchantments != null)
							for (int i = minion.AppliedEnchantments.Count - 1; i >= 0; i--)
								minion.AppliedEnchantments[i].Remove();
						minion.ResetAttributes();
						minion.NativeTags.Remove(GameTag.RUSH);
						minion.AttackableByRush = false;
						g.RushMinions.Remove(minion.Id);
						Generic.ShuffleIntoDeck(c, creator, minion);
					})
				}
			});
			cards["VAC_931"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target) || target.Zone != target.Controller.BoardZone || target.ToBeDestroyed)
						return;
					int stolen = System.Math.Min(4, target.AttackDamage);
					BoardEffects.Enchant(g, s, target, "VAC_931e");
					if (stolen > 0)
						BoardEffects.Enchant(g, s, c.Hero, "VAC_931e1", stolen);
				})
			});
			cards["VAC_931e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(-4)) { IsOneTurnEffect = true }
			});
			cards["VAC_931e1"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true, IsOneTurnEffect = true }
			});

			cards["VAC_932"] = new CardDef();
			cards["VAC_956"] = new CardDef();
		}

		private static void DefineCarress(IDictionary<string, CardDef> cards)
		{
			// Each form's two schools follow the Battlecry order printed on that form.
			var schools = new (int First, int Second)[]
			{
				(1, 2), (1, 3), (1, 4), (1, 5), (1, 6), (1, 7),
				(2, 3), (2, 4), (2, 5), (2, 6), (2, 7),
				(4, 3), (5, 3), (6, 3), (7, 3), (4, 5), (4, 6), (4, 7),
				(5, 6), (5, 7), (7, 6)
			};
			cards["VAC_449"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerActivation = TriggerActivation.HAND,
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p is Spell && p.Card[GameTag.SPELL_SCHOOL] is >= 1 and <= 7),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion baseForm) || baseForm.Zone != c.HandZone ||
							!(t is Spell spell))
							return;
						int school = spell.Card[GameTag.SPELL_SCHOOL];
						int firstSchool = baseForm[GameTag.TAG_SCRIPT_DATA_NUM_1];
						if (firstSchool == 0)
						{
							baseForm[GameTag.TAG_SCRIPT_DATA_NUM_1] = school;
							return;
						}
						int index = System.Array.FindIndex(schools, pair => pair.First == firstSchool && pair.Second == school ||
							pair.First == school && pair.Second == firstSchool);
						if (index >= 0)
						{
							baseForm.NativeTags.Remove(GameTag.TAG_SCRIPT_DATA_NUM_1);
							Generic.ChangeEntityBlock(c, baseForm, Cards.FromId(CarressForm(index)), false);
						}
					})
				}
			});

			ISimpleTask[] effects =
			{
				null,
				new DrawTask(2),
				new DamageTask(6, EntityType.OP_HERO),
				new CustomTask((g, c, s, t, st) =>
				{
					var targets = BoardEffects.Row(c.Opponent).Where(m => !m.Untouchable && !m.ToBeDestroyed).ToList();
					for (int i = 0; i < 3 && targets.Count > 0; i++)
					{
						Minion minion = BoardEffects.RandomOf(g, targets);
						targets.Remove(minion);
						ComplexTask.Freeze(EntityType.TARGET).Process(g, c, s, minion);
					}
				}),
				ComplexTask.Create(new AddEnchantmentTask("VAC_449e1", EntityType.SOURCE),
					new SetGameTagTask(GameTag.TAUNT, 1, EntityType.SOURCE)),
				new HealTask(6, EntityType.HERO),
				new CustomTask((g, c, s, t, st) =>
				{
					var targets = BoardEffects.Row(c.Opponent).Where(m => !m.Untouchable && !m.ToBeDestroyed).ToList();
					for (int i = 0; i < 2 && targets.Count > 0; i++)
					{
						Minion minion = BoardEffects.RandomOf(g, targets);
						targets.Remove(minion);
						minion.ToBeDestroyed = true;
					}
				}),
				new DamageTask(2, EntityType.OP_MINIONS)
			};
			for (int i = 0; i < schools.Length; i++)
			{
				var pair = schools[i];
				cards[CarressForm(i)] = new CardDef(new Power { PowerTask = ComplexTask.Create(effects[pair.First], effects[pair.Second]) });
			}
			cards["VAC_449e1"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });
		}

		private static string CarressForm(int index) => index == 0 ? "VAC_449t" : "VAC_449t" + index;
	}
}
