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
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M68 = SabberStoneCore.CardSets.Standard.DeckMechanics;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// subsystems D and E.
	/// Hero Power: a temporary Hero Power that swaps back after N uses keeps the replaced power in SETASIDE (as
	/// <see cref="ReplaceHeroPower"/> does) and returns that same entity; "fire your Hero Power at all enemies" runs the
	/// power's own task once per enemy (replay of BAR_544: hero first, then the minions left to right, one POWER block
	/// each); "your Hero Power gives N more Attack" and "the next Hero Power freezes" hang on the INSPIRE event through
	/// <see cref="OnHeroPowerUsed"/>.
	/// Relics: "Improve your future Relics" is a player counter read by every Relic when it is cast.
	/// </summary>
	internal static class HeroPowerRelicCardsGen
	{
		/// <summary>Entity id of the Hero Power a temporary one replaced (0 = none).</summary>
		internal const GameTag StoredHeroPower = (GameTag)91201;
		/// <summary>Uses left before the temporary Hero Power swaps back.</summary>
		internal const GameTag TemporaryUses = (GameTag)91202;
		/// <summary>Groovy Cat: extra hero Attack this turn granted by each Hero Power use.</summary>
		internal const GameTag HeroPowerAttack = (GameTag)91203;
		/// <summary>Amplified Snowflurry: the next Hero Power freezes its target (count of pending freezes).</summary>
		internal const GameTag NextHeroPowerFreezes = (GameTag)91204;
		/// <summary>Relics cast this game by the player (each improves the later ones by 1).</summary>
		internal const GameTag RelicLevel = (GameTag)91205;
		/// <summary>Relic Vault: the next Relic this turn casts twice (turn number + 1; 0 = off).</summary>
		internal const GameTag RelicVaultTurn = (GameTag)91206;

		internal static readonly string[] Relics = { "REV_508", "REV_834", "REV_943" };

		/// <summary>The basic Hero Powers under the IDs the engine loads (the server's HERO_01bp..HERO_09bp are the same
		/// powers; the engine keeps the classic IDs), plus Demon Claws and Ghoul Charge.</summary>
		private static readonly string[] BasicHeroPowers =
		{
			"CS2_102", "CS2_049", "CS2_083b", "CS2_101", "DS1h_292", "CS2_017",
			"CS2_056", "CS2_034", "CS1h_001", "HERO_10bp", "HERO_11bp"
		};

		/// <summary>Replaces the Hero Power for <paramref name="uses"/> uses, remembering the original one.</summary>
		internal static HeroPower SwapTemporarily(Game g, Controller c, Card power, int uses)
		{
			int stored = c[StoredHeroPower];
			HeroPower old = c.Hero.HeroPower;
			new ReplaceHeroPower(power).Process(g, c, c.Hero, null);
			if (stored == 0)
				c[StoredHeroPower] = old.Id;   // a second swap keeps the very first power to return to
			c[TemporaryUses] = uses;
			return c.Hero.HeroPower;
		}

		private static void SwapBack(Game g, Controller c)
		{
			int id = c[StoredHeroPower];
			c[StoredHeroPower] = 0;
			c[TemporaryUses] = 0;
			if (id == 0 || !g.IdEntityDic.TryGetValue(id, out IPlayable stored) || !(stored is HeroPower original))
				return;
			HeroPower temporary = c.Hero.HeroPower;
			temporary.ActivatedTrigger?.Remove();
			temporary.OngoingEffect?.Remove();
			if (original.Zone != null)
				original.Zone.Remove(original);
			c.SetasideZone.Add(temporary);
			c.Hero.HeroPower = original;
			original.Power?.Trigger?.Activate(original);
			original.Power?.Aura?.Activate(original);
		}

		/// <summary>Hook after every Hero Power use (Generic.HeroPowerBlock, after INSPIRE).</summary>
		internal static void OnHeroPowerUsed(Controller c, ICharacter target, HeroPower used)
		{
			Game g = c.Game;
			if (c[HeroPowerAttack] > 0)
				Effects.Attack_N(c[HeroPowerAttack]).ApplyTo(c.Hero, true);
			if (c[NextHeroPowerFreezes] > 0)
			{
				c[NextHeroPowerFreezes] = 0;
				if (target != null && !target.ToBeDestroyed && (target is Hero || target.Zone?.Type == Zone.PLAY))
					target.IsFrozen = true;
			}
			// The uses of a temporary Hero Power count its own uses; the second Hero Power (Thal'ena) is another power.
			if (used != c.Hero.SecondHeroPower && c[StoredHeroPower] != 0 && c[TemporaryUses] > 0 && --c[TemporaryUses] == 0)
				SwapBack(g, c);
		}

		/// <summary>Runs the Hero Power's task against every enemy (hero first, then the board left to right).</summary>
		private static void FireAtAllEnemies(Game g, Controller c)
		{
			HeroPower power = c.Hero.HeroPower;
			var enemies = new List<ICharacter> { c.Opponent.Hero };
			enemies.AddRange(c.Opponent.BoardZone.GetAll().Where(m => !(m is Location) && !m.Untouchable));
			foreach (ICharacter enemy in enemies)
			{
				if (enemy.ToBeDestroyed || enemy.Health <= 0)
					continue;
				if (power.Card.RequiresTarget || power.Card.RequiresTargetIfAvailable)
				{
					if (!power.IsValidPlayTarget(enemy))
						continue;
					power.ActivateTask(PowerActivation.POWER, enemy);
				}
				else
					power.ActivateTask(PowerActivation.POWER);
				g.ProcessTasks();
				g.DeathProcessingAndAuraUpdate();
			}
		}

		private static void Relic(Game g, Controller c, IEntity s, Action<int> once)
		{
			bool twice = c[RelicVaultTurn] == g.Turn + 1;
			if (twice)
				c[RelicVaultTurn] = 0;
			for (int i = 0; i < (twice ? 2 : 1); i++)
			{
				once(1 + c[RelicLevel]);
				c[RelicLevel]++;
			}
		}

		private static void RelicOfDimensions(Game g, Controller c, IEntity s, int n)
		{
			for (int i = 0; i < 2; i++)
			{
				IPlayable drawn = Generic.Draw(c);
				if (drawn != null && drawn.Zone == c.HandZone)
					M85.ReduceCost(g, s, drawn, n);
			}
		}

		private static void RelicOfExtinction(Game g, Controller c, IEntity s, int n)
		{
			for (int i = 0; i < 2; i++)
			{
				List<Minion> enemies = M85.EnemyMinions(c);
				if (enemies.Count == 0)
					return;
				g.OnRandomHappened(enemies.Count > 1);
				M85.Hit(s, enemies[g.Random.Next(enemies.Count)], n);
			}
		}

		private static void RelicOfPhantasms(Game g, Controller c, IEntity s, int n)
		{
			for (int i = 0; i < 2; i++)
			{
				Minion spirit = M85.Summon(g, c, s, Cards.FromId("REV_943t"));
				if (spirit == null)
					return;
				spirit.AttackDamage = n;
				spirit.BaseHealth = n;
			}
		}

		private static void CastRelicCopy(Game g, Controller c, IEntity source, string id)
		{
			var spell = (Spell)Entity.FromCard(c, Cards.FromId(id), new EntityData { { GameTag.CREATOR, source.Id } });
			c.SetasideZone.Add(spell);
			Generic.CastSpell.Invoke(c, g, spell, null, 0);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// ---------------- D. Hero Power ----------------

			// [TLC_632] Story of Sulfuras - Swap your Hero Power to "Deal 8 damage to a random enemy." After 2 uses, swap back.
			cards["TLC_632"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => SwapTemporarily(g, c, Cards.FromId("TLC_632t"), 2))
			});
			// [TLC_632t] DIE, INSECT! - Deal 8 damage to a random enemy. Hero Power damage: Spell Damage does not apply.
			cards["TLC_632t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<ICharacter> enemies = M85.Enemies(c);
					if (enemies.Count == 0)
						return;
					g.OnRandomHappened(enemies.Count > 1);
					M85.Hit(s, enemies[g.Random.Next(enemies.Count)], 8, false);
				})
			});

			// [BAR_323] Yoink! - Discover a Hero Power and set its Cost to (0). Swap back after 2 uses.
			// Replay: three basic Hero Powers of other classes (HERO_04bp/05bp/08bp offered to a Rogue).
			cards["BAR_323"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] pool = BasicHeroPowers.Select(Cards.FromId)
						.Where(p => p != null && p.Class != c.HeroClass && p.Id != c.Hero.HeroPower.Card.Id).ToArray();
					g.OnRandomHappened(true);
					Card[] offered = pool.OrderBy(_ => g.Random.Next()).Take(3).ToArray();
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK, offered,
						new CustomTask((g2, c2, source, picked, st2) =>
						{
							HeroPower power = SwapTemporarily(g2, c2, picked.Card, 2);
							Generic.AddEnchantmentBlock(g2, Cards.FromId("BAR_323e"), (IPlayable)source, power);
						}));
				})
			});
			cards["BAR_323e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) });

			// [GDB_846] Exarch Naielle - Battlecry: Replace your Hero Power with Tracking (Discover a card from your deck).
			cards["GDB_846"] = new CardDef(new Power { PowerTask = new ReplaceHeroPower(Cards.FromId("GDB_846hp")) });
			cards["GDB_846hp"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M64.DiscoverFromDeck(g, c, s, p => true, null))
			});

			// [TTN_717] Algalon the Observer - Battlecry: Replace your Hero Power with Algalon's Vision.
			cards["TTN_717"] = new CardDef(new Power { PowerTask = new ReplaceHeroPower(Cards.FromId("TTN_717t")) });
			// [TTN_717t] Algalon's Vision - Look at the top card of your opponent's deck. You may put it on the bottom.
			cards["TTN_717t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.Opponent.DeckZone.Count == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.CAST,
						new[] { Cards.FromId("TTN_717t2"), Cards.FromId("TTN_717t3") }, null);
				})
			});
			// [TTN_717t2] Keep on Top! - nothing happens.
			cards["TTN_717t2"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) => { }) });
			// [TTN_717t3] Put on Bottom! - the top card of the opponent's deck goes to the bottom.
			cards["TTN_717t3"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.Opponent.DeckZone.Count > 1)
						M68.PutOnBottom(c.Opponent, c.Opponent.DeckZone.TopCard);
				})
			});

			// [BAR_544] Reckless Apprentice - Battlecry: Fire your Hero Power at all enemies.
			cards["BAR_544"] = new CardDef(new Power { PowerTask = new CustomTask((g, c, s, t, st) => FireAtAllEnemies(g, c)) });

			// [AV_115] Amplified Snowflurry - Battlecry: Your next Hero Power costs (0) and Freezes the target.
			cards["AV_115"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					c[NextHeroPowerFreezes] = 1;
					Generic.AddEnchantmentBlock(g, Cards.FromId("AV_115e5"), (IPlayable)s, c);
				})
			});
			// [AV_115e5] as Tour Guide (SCH_312e): a Hero Power aura on the controller, removed by the next INSPIRE.
			cards["AV_115e5"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HEROPOWER, Effects.SetCost(0)),
				Trigger = new Trigger(TriggerType.INSPIRE)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = RemoveEnchantmentTask.Task
				}
			});

			// [FIR_908] Charred Chameleon - Battlecry: If you've used your Hero Power this turn, give a friendly minion +1/+2 and Rush.
			cards["FIR_908"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_FRIENDLY_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.HeroPowerActivationsThisTurn > 0 && t is Minion m)
						Generic.AddEnchantmentBlock(g, Cards.FromId("FIR_908e3"), (IPlayable)s, m);
				})
			})
			{
				TargetingAvailability = (c, card) => c.HeroPowerActivationsThisTurn > 0
			};
			cards["FIR_908e3"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), Effects.Health_N(2), new Effect(GameTag.RUSH, EffectOperator.SET, 1))
			});

			// [ETC_385] Groovy Cat - Battlecry and Deathrattle: Your Hero Power gives your hero 1 more Attack this game.
			cards["ETC_385"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => c[HeroPowerAttack]++),
				DeathrattleTask = new CustomTask((g, c, s, t, st) => c[HeroPowerAttack]++)
			});

			// [EDR_477] Glowroot Lure - Taunt. Costs (1) less for each time you used your Hero Power this game.
			cards["EDR_477"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.NumTimesHeroPowerUsedThisGame)
			});

			// ---------------- E. Relics ----------------

			// [REV_508] Relic of Dimensions - Draw two cards and reduce their Cost by (1). Improve your future Relics.
			cards["REV_508"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Relic(g, c, s, n => RelicOfDimensions(g, c, s, n)))
			});
			// [REV_834] Relic of Extinction - Deal 1 damage to a random enemy minion, twice. Improve your future Relics.
			cards["REV_834"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Relic(g, c, s, n => RelicOfExtinction(g, c, s, n)))
			});
			// [REV_943] Relic of Phantasms - Summon two 1/1 Spirits. Improve your future Relics.
			cards["REV_943"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Relic(g, c, s, n => RelicOfPhantasms(g, c, s, n)))
			});
			cards["REV_943t"] = new CardDef();

			// [REV_942] Relic Vault - The next Relic you play this turn casts twice.
			EmeraldDreamMechanics.UntargetedLocations.Add("REV_942");
			cards["REV_942"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => c[RelicVaultTurn] = g.Turn + 1)
			});

			// [REV_937] Artificer Xy'mox - Battlecry: Discover and cast a Relic. Infuse (5): Cast all three instead.
			cards["REV_937"] = new CardDef(new Power
			{
				Trigger = MultiKeywordCardsGen.Infuse(5, "REV_937t"),
				PowerTask = new CustomTask((g, c, s, t, st) =>
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.CAST,
						Relics.Select(Cards.FromId).ToArray(), null))
			});
			// [REV_937t] Artificer Xy'mox (Infused) - Battlecry: Cast all three Relics.
			cards["REV_937t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (string id in Relics)
						CastRelicCopy(g, c, s, id);
				})
			});
		}
	}
}
