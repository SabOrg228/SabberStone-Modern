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
using SabberStoneCore.Model.Zones;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;
using M86 = SabberStoneCore.CardSets.Standard.CataclysmMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Attack and spell triggers, damage modifiers, opponent summons.</summary>
	internal static class BloodboundImpCardsGen
	{
		private const GameTag Zerg = (GameTag)3457;

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [SW_084] Bloodbound Imp - Whenever this attacks, deal 2 damage to your hero.
			cards["SW_084"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) => M86.Hit(s, c.Hero, 2))
				}
			});

			// [SCH_276] Magehunter - Rush. Whenever this attacks a minion, Silence it.
			cards["SCH_276"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (g.CurrentEventData?.EventTarget is Minion defender && defender.Zone?.Type == Zone.PLAY)
							defender.Silence();
					})
				}
			});

			// [CORE_BT_510] Wrathspike Brute - Taunt. After this is attacked, deal 1 damage to all enemies.
			cards["CORE_BT_510"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.ENEMY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!ReferenceEquals(g.CurrentEventData?.EventTarget, s) || !(s is Minion brute) || brute.Zone?.Type != Zone.PLAY)
							return;
						foreach (ICharacter enemy in M74.Row(c.Opponent).Cast<ICharacter>().Append(c.Opponent.Hero).ToList())
							if (enemy.Health > 0 && !enemy.ToBeDestroyed)
								M86.Hit(s, enemy, 1);
					})
				}
			});

			// [CORE_CATA_004] Rehgar Earthfury - After this or an adjacent minion attacks, get a Lightning Bolt.
			cards["CORE_CATA_004"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion rehgar) || rehgar.Zone?.Type != Zone.PLAY ||
							!(g.CurrentEventData?.EventSource is Minion attacker) || attacker.Controller != c)
							return;
						if (attacker == rehgar ||
							attacker.Zone?.Type == Zone.PLAY && System.Math.Abs(attacker.ZonePosition - rehgar.ZonePosition) == 1)
							M85.AddToHand(c, s, Cards.FromId("CORE_EX1_238"));
					})
				}
			});

			// [CORE_SCH_605] Lake Thresher - Also damages the minions next to whomever this attacks.
			// The cleave is applied in Actions/Attack.cs next to Dread Corsair's sibling DMF_070.
			cards["CORE_SCH_605"] = new CardDef();

			// [SC_009] Lurker - After a friendly minion attacks, deal 1 damage to a random enemy (or 2 if your minion is a Zerg).
			cards["SC_009"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(g.CurrentEventData?.EventSource is Minion attacker) || attacker.Controller != c)
							return;
						List<ICharacter> enemies = M74.Row(c.Opponent).Cast<ICharacter>().Append(c.Opponent.Hero)
							.Where(e => e.Health > 0 && !e.ToBeDestroyed).ToList();
						ICharacter victim = M74.RandomOf(g, enemies);
						if (victim != null)
							M86.Hit(s, victim, attacker.Card[Zerg] == 1 ? 2 : 1);
					})
				}
			});

			// [CORE_BAR_878] Veteran Warmedic - After you cast a Holy spell, summon a 2/2 Medic with Lifesteal.
			cards["CORE_BAR_878"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t != null && t.Card[GameTag.SPELL_SCHOOL] == TheUnseenAtlasDrawCardsGen.HolySpellSchool)
							M85.Summon(g, c, s, Cards.FromId("BAR_878t"));
					})
				}
			});

			// [EDR_254] Animated Moonwell - After you cast a spell, gain Attack equal to its Cost.
			cards["EDR_254"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t != null && t.Cost > 0)
							M74.Enchant(g, s, s, "EDR_254e1", t.Cost);
					})
				}
			});
			cards["EDR_254e1"] = new CardDef(new Power
			{
				Enchant = SabberStoneCore.Enchants.Enchants.AddAttackScriptTag
			});

			// [VAC_531] Bayfin Bodybuilder - After a minion is summoned for your opponent during your turn, Silence and destroy it.
			cards["VAC_531"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_SUMMON)
				{
					TriggerSource = TriggerSource.ENEMY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (g.CurrentPlayer != c || !(t is Minion summoned) || summoned.Zone?.Type != Zone.PLAY)
							return;
						summoned.Silence();
						summoned.Destroy();
					})
				}
			});

			// [VAC_421] Snoozin' Zookeeper - Battlecry: Summon an 8/8 Beast for your opponent. It attacks all of their minions.
			cards["VAC_421"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion beast = M85.Summon(g, c.Opponent, s, Cards.FromId("VAC_421t"));
					if (beast == null)
						return;
					foreach (Minion victim in M74.Row(c.Opponent).Where(m => m != beast).ToList())
					{
						if (beast.Zone?.Type != Zone.PLAY || beast.ToBeDestroyed || victim.Zone?.Type != Zone.PLAY || victim.Health <= 0)
							continue;
						EventMetaData outer = g.CurrentEventData;
						Generic.AttackBlock.Invoke(c.Opponent, beast, victim, true, false);
						c.Opponent.NumOptionsPlayedThisTurn--;
						g.CurrentEventData = outer;
					}
				})
			});

			// [BT_733] Mo'arg Artificer - All minions take double damage from spells.
			// [TIME_060] Quantum Destabilizer - This minion takes double damage from all sources.
			// Both are applied in AstralAutomatonCardsGen.ModifyDamage (they need the damage pipeline, not a trigger).
			cards["BT_733"] = new CardDef();
			cards["TIME_060"] = new CardDef();

			// [CORE_SCH_717] Keymaster Alabaster - same as SCH_717 .
			cards["CORE_SCH_717"] = cards["SCH_717"];
		}
	}
}
