// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Card effects that reuse the shared keyword implementations.
	/// </summary>
	internal static class CreatureOfTheSacredCaveCardsGen
	{
		private static readonly Dictionary<PlayReq, int> FriendlyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> AnyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> EnemyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			SacredCave(cards);
			ThreshridersBlessing(cards);
			Vyranoth(cards);
			Schism(cards);
			Chromatus(cards);
			ChowDown(cards);
			BronzeRedeemer(cards);
			SheepMask(cards);
			GoldpetalDrake(cards);
			SleepParalysis(cards);
			Eventuality(cards);
			SmokeBomb(cards);
			FlamesOfTheFirelord(cards);
			EmberscarredWhelp(cards);
			MagmaHound(cards);
			Tankgineer(cards);
		}

		private static void SacredCave(IDictionary<string, CardDef> cards)
		{
			// Recast one Holy spell played this turn.  The source minion is preferred
			// as target when the spell accepts it, matching the server replay order.
			cards["TLC_430"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion source)) return;
							Card[] spells = c.HolySpellsCastThisTurn.ToArray();
						if (spells.Length == 0) return;
						Card card = spells[g.Random.Next(spells.Length)];
						g.OnRandomHappened(spells.Length > 1);
						List<ICharacter> valid = card.GetValidPlayTargets(in c);
						ICharacter target = valid.Contains(source) ? source : valid.Count == 0 ? null : valid[g.Random.Next(valid.Count)];
						if (card.MustHaveTargetToPlay && target == null) return;
						Spell copy = Entity.FromCard(in c, in card) as Spell;
						if (copy == null) return;
						Generic.CastSpell(c, g, copy, target, card.ChooseOne ? g.Random.Next(1, 3) : 0);
					})
				}
			});
		}

		private static void ThreshridersBlessing(IDictionary<string, CardDef> cards)
		{
			cards["TLC_477"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = new AddEnchantmentTask("TLC_477e", EntityType.TARGET)
			});
			cards["TLC_477e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(4)),
				DeathrattleTask = ComplexTask.SummonRandomMinion(GameTag.COST, 4)
			});
		}

		private static void Vyranoth(IDictionary<string, CardDef> cards)
		{
			cards["CATA_213"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.StartingMinionCost != 100)
						return;
					List<IPlayable> minions = c.DeckZone.Where(p => p.Card.Type == CardType.MINION).ToList();
					if (minions.Count == 0)
						return;
					for (int i = 0; i < 100; i++)
					{
						IPlayable target = minions[g.Random.Next(minions.Count)];
						Generic.AddEnchantmentBlock(g,
							Cards.FromId(g.Random.Next(2) == 0 ? "CATA_213e" : "CATA_213e2"),
							(IPlayable)s, target);
					}
					g.OnRandomHappened(minions.Count > 1);
				})
			});
			cards["CATA_213e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });
			cards["CATA_213e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.Health_N(1)) });
		}

		private static void Schism(IDictionary<string, CardDef> cards)
		{
			cards["CATA_306"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new AddEnchantmentTask("CATA_306e", EntityType.TARGET),
					new SummonCopyTask(EntityType.TARGET)),
				Trigger = ShatterCardsGen.SplitTrigger()
			});
			cards["CATA_306t1"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = new AddEnchantmentTask("CATA_306e", EntityType.TARGET),
				Trigger = ShatterCardsGen.MergeTrigger()
			});
			cards["CATA_306t2"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = new SummonCopyTask(EntityType.TARGET)
			});
			cards["CATA_306e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3), Effects.CantBeTargetedBySpellsAndHeroPowers)
			});
		}

		private static void Chromatus(IDictionary<string, CardDef> cards)
		{
			// CardLoader supplies the Colossal +4 appendages.  Each head removes its
			// corresponding keyword from the linked Chromatus when it dies.  The
			// native limb spawn path records DISPLAYED_CREATOR, so two Chromatus on
			// one board cannot cross-link their deathrattles.
			cards["CATA_432"] = new CardDef();
			cards["CATA_432t1"] = Head((chromatus) => chromatus.HasTaunt = false);
			cards["CATA_432t2"] = Head((chromatus) => chromatus.HasLifeSteal = false);
			cards["CATA_432t3"] = Head((chromatus) => chromatus.CantBeTargetedBySpells = false);
			cards["CATA_432t4"] = Head((chromatus) => chromatus.HasDivineShield = false);
		}

		private static CardDef Head(Action<Minion> removeKeyword)
		{
			return new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion head)) return;
					int parentId = head[GameTag.DISPLAYED_CREATOR];
					if (parentId <= 0 || !g.IdEntityDic.TryGetValue(parentId, out IPlayable parent)) return;
					if (parent is Minion chromatus && chromatus.Card.Id == "CATA_432"
						&& chromatus.Controller == c && chromatus.Zone == c.BoardZone)
						removeKeyword(chromatus);
				})
			});
		}

		private static void ChowDown(IDictionary<string, CardDef> cards)
		{
			cards["CATA_465"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Minion> summoned = new List<Minion>();
					for (int i = 0; i < 5 && !c.BoardZone.IsFull; i++)
					{
						Minion m = Entity.FromCard(c, Cards.FromId("CATA_465t")) as Minion;
						if (m == null) break;
						Generic.SummonBlock.Invoke(g, m, -1, s);
						summoned.Add(m);
					}
					if (c.TrySpendCorpses(8))
						foreach (Minion m in summoned.Where(p => p.Zone == c.BoardZone)) m.IsRush = true;
				})
			});
		}

		private static void BronzeRedeemer(IDictionary<string, CardDef> cards)
		{
			cards["CATA_478"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion source) || source.Zone != c.BoardZone || c.BoardZone.IsFull) return;
						Minion dragon = Entity.FromCard(c, Cards.FromId("CATA_478t")) as Minion;
						if (dragon == null) return;
						dragon.AttackDamage = source.AttackDamage;
						dragon.BaseHealth = source.BaseHealth;
						Generic.SummonBlock.Invoke(g, dragon, -1, source);
					})
				}
			});
		}

		private static void SheepMask(IDictionary<string, CardDef> cards)
		{
			cards["DINO_429"] = new CardDef(AnyMinionTarget, new Power
			{
				PowerTask = new AddEnchantmentTask("DINO_429e", EntityType.TARGET)
			});
			cards["DINO_429e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetAttack(1), Effects.SetMaxHealth(1)),
				DeathrattleTask = new DamageTask(2, EntityType.ALLMINIONS)
			});
		}

		private static void GoldpetalDrake(IDictionary<string, CardDef> cards)
		{
			cards["EDR_451"] = new CardDef(new Power
			{
				PowerTask = M64.ImbueTask(),
				DeathrattleTask = M64.ImbueTask()
			});
		}

		private static void SleepParalysis(IDictionary<string, CardDef> cards)
		{
			cards["EDR_490"] = new CardDef(new[] { "EDR_490a", "EDR_490b" }, new Power());
			cards["EDR_490a"] = new CardDef(new Power { PowerTask = new SummonTask("EDR_490t", 2) });
			cards["EDR_490b"] = new CardDef(EnemyMinionTarget,
				new Power { PowerTask = new DestroyTask(EntityType.TARGET) });
			cards["EDR_490t"] = new CardDef();
		}

		private static void Eventuality(IDictionary<string, CardDef> cards)
		{
			cards["END_000"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
			}, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(2, EntityType.TARGET, true), M64.ImbueTask())
			});
		}

		private static void SmokeBomb(IDictionary<string, CardDef> cards)
		{
			cards["FIR_920"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
						Card[] choices = M64.DiscoverChoices(g, c, card => card.Type == CardType.MINION &&
							(card.Combo || card[GameTag.BATTLECRY] > 0 || card.Stealth));
					if (choices.Length == 0) return;
					M64.DiscoverWithDarkGift(g, c, s, choices);
				})
			});
		}

		private static void FlamesOfTheFirelord(IDictionary<string, CardDef> cards)
		{
			cards["FIR_923"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion[] enemies = c.Opponent.BoardZone.GetAll().Where(m => !m.ToBeDestroyed).ToArray();
					if (enemies.Length == 0) return;
					int amount = c.HandZone.Any(p => p.Cost >= 8) ? 8 : 4;
					g.OnRandomHappened(enemies.Length > 1);
					Minion enemy = enemies[g.Random.Next(enemies.Length)];
					new DamageTask(amount, EntityType.TARGET, true).Process(g, c, s, enemy, st);
				})
			});
		}

		private static void EmberscarredWhelp(IDictionary<string, CardDef> cards)
		{
			cards["FIR_927"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] choices = M64.DiscoverChoices(g, c, card => card.Cost == 5);
					if (choices.Length > 0)
						M64.DiscoverWithDarkGift(g, c, s, choices, gift: false);
					Generic.AddEnchantmentBlock(g, Cards.FromId("FIR_927e"), (IPlayable)s, c);
				})
			});
			// The mana grant belongs to the controller, so it remains armed if the
			// Whelp dies before the next turn starts.  The metadata row is supplied
			// by the card set loader alongside FIR_927.
			cards["FIR_927e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Generic.AddTempMana(c, 1);
						if (s is Enchantment enchantment)
							enchantment.Remove();
					})
				}
			});
		}

		private static void MagmaHound(IDictionary<string, CardDef> cards)
		{
			cards["FIR_953"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion hound) || hound.Zone != c.BoardZone || hound.ToBeDestroyed) return;
						if (!(g.CurrentEventData?.EventTarget is Minion)) return;
						int damage = hound.AttackDamage;
						for (int i = 0; i < damage; i++)
						{
							ICharacter[] enemies = M74.Row(c.Opponent).Where(m => !m.ToBeDestroyed).Cast<ICharacter>()
								.Concat(new[] { (ICharacter)c.Opponent.Hero })
								.Where(character => !character.ToBeDestroyed).ToArray();
							if (enemies.Length == 0) break;
							g.OnRandomHappened(true);
							Generic.DamageCharFunc.Invoke(hound, enemies[g.Random.Next(enemies.Length)], 1, false);
						}
					})
				}
			});
		}

		private static void Tankgineer(IDictionary<string, CardDef> cards)
		{
			cards["TIME_017"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.BoardZone.IsFull) return;
					new SummonTask("GVG_079").Process(g, c, s, t, st);
				})
			});
		}
	}
}
