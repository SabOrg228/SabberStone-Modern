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
using Herald = SabberStoneCore.CardSets.Standard.HeraldMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>battlecry and trigger minions, weapons, the Lo'Gosh family.</summary>
	internal static class LoGoshBloodFighterMinionsCardsGen
	{
		private static readonly Dictionary<PlayReq, int> Minion = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> AnyTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }
		};

		private static readonly Dictionary<PlayReq, int> FriendlyMinionIfAvailable = M74.FriendlyMinionIfAvailable;

		private static readonly string[] BloodFighters = { "TIME_850", "TIME_850t", "TIME_850t1" };

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [TIME_713] Time Adm'ral Hooktail - Battlecry: Summon a 0/8 Chest for your opponent. It's FULL of Coins!
			cards["TIME_713"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M85.Summon(g, c.Opponent, s, Cards.FromId("TIME_713t")))
			});
			cards["TIME_713t"] = new CardDef(new Power
			{
				// Deathrattle: Fill your opponent's hand with Coins.
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					while (!c.Opponent.HandZone.IsFull)
						M86.AddCoin(c.Opponent, s);
				})
			});

			// [TIME_025] Twilight Timehopper - Battlecry: Shuffle 2 Shreds of Time into your deck.
			cards["TIME_025"] = new CardDef(new Power { PowerTask = new AddCardTo("TIME_025t", EntityType.DECK, 2) });

			// [EDR_259] Ursol - Battlecry: Cast the highest Cost spell from your hand as an Aura that lasts 3 turns.
			// Replay: the spell leaves the hand and an aura in the secret zone casts a copy at the start of each turn
			// (EDR_259e1 is an Objective spell: ObjectiveMechanics.Begin puts it there).
			cards["EDR_259"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> spells = c.HandZone.Where(p => p.Card.Type == CardType.SPELL).ToList();
					if (spells.Count == 0) return;
					int top = spells.Max(p => p.Card.Cost);
					IPlayable pick = M74.RandomOf(g, spells.Where(p => p.Card.Cost == top).ToList());
					Card card = pick.Card;
					Generic.RemoveFromZone.Invoke(c, pick);
					ObjectiveMechanics.Begin(g, c, Cards.FromId("EDR_259e1"), 3);
					Enchantment aura = c.AppliedEnchantments?.LastOrDefault(e => e.Card.Id == "EDR_259e1");
					if (aura != null) aura.CapturedCard = card;
				})
			});
			cards["EDR_259e1"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var aura = (Enchantment)s;
						if (aura.CapturedCard != null)
							M69.Recast(g, c, aura, aura.CapturedCard, true);
						if (--aura[GameTag.TAG_SCRIPT_DATA_NUM_1] <= 0)
							aura.Remove();
					})
				}
			});

			// [CATA_458] Archmage Kalec - Battlecry: Give all spells in your hand and deck Spell Damage +1.
			cards["CATA_458"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable p in c.HandZone.Concat(c.DeckZone).Where(p => p.Card.Type == CardType.SPELL).ToList())
						M74.Enchant(g, s, p, "CATA_458e");
				})
			});
			cards["CATA_458e"] = new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, 1)) });

			// [TIME_015] Hardlight Protector - Divine Shield. Battlecry: Restore 3 Health to your hero and give them Divine Shield.
			cards["TIME_015"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					new HealTask(3, EntityType.HERO).Process(g, c, s, t, st);
					c.Hero[GameTag.DIVINE_SHIELD] = 1;
				})
			});

			// [CORE_RLK_657] Underking - Rush. Battlecry and Deathrattle: Gain 6 Armor.
			cards["CORE_RLK_657"] = new CardDef(new Power { PowerTask = new ArmorTask(6), DeathrattleTask = new ArmorTask(6) });

			// [CATA_591] Commander Geddon - Battlecry: Instead of drawing each turn, Discover a card from your deck.
			// It costs (3) less. Destroy the others. (Game.MainDraw asks CataclysmMechanics.ReplaceTurnDraw.)
			cards["CATA_591"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("CATA_591e", EntityType.CONTROLLER) });

			// [END_012] Hand of Infinity - Can't attack heroes. Battlecry: Set this weapon's Attack to INFINITY this turn!
			// Replay: ATK = 2147483647; the engine uses 10^9 so that sums with other bonuses cannot overflow. The one-turn Attack sits
			// on the hero: an Attack effect on a Weapon cannot be removed again.
			cards["END_012"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HERO, new Effect(GameTag.CANNOT_ATTACK_HEROES, EffectOperator.SET, 1)),
				PowerTask = new AddEnchantmentTask("END_012e", EntityType.HERO)
			});
			cards["END_012e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(999999996)) { IsOneTurnEffect = true }   // 4 + 999999996; weapon effects cannot be undone, the hero carries the one-turn Attack
			});

			// [EDR_253] Ursine Maul - After your hero attacks, draw a card.
			cards["EDR_253"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK) { TriggerSource = TriggerSource.HERO, SingleTask = new DrawTask() }
			});

			// [CATA_467] Command Claw - After your hero attacks, give a random friendly minion +2 Attack.
			cards["CATA_467"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Minion m = M74.RandomOf(g, M74.Row(c).Where(x => !x.ToBeDestroyed).ToList());
						if (m != null) M74.Enchant(g, s, m, "CATA_467e");
					})
				}
			});
			cards["CATA_467e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2)) });

			// [ETC_813] Jazz Bass - Deathrattle: Your next spell costs (1) less. (Overload while equipped to improve!)
			cards["ETC_813"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					Generic.AddEnchantmentBlock(g, Cards.FromId("ETC_813e"), (IPlayable)s, c))
			});
			cards["ETC_813e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
				{
					Condition = SelfCondition.IsSpell,
					RemoveTrigger = (TriggerType.CAST_SPELL, null)
				}
			});

			// [EDR_812] Grotesque Runeblade - Battlecry: If the last card you played had an Unholy rune, gain +1 Attack.
			// Repeat for Blood and +1 Durability.
			cards["EDR_812"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<PlayHistoryEntry> history = c.PlayHistory.Where(e => e.SourceId != s.Id).ToList();
					if (history.Count == 0) return;
					Card last = history[history.Count - 1].SourceCard;
					if (last[GameTag.COST_UNHOLY] > 0)
						M74.Enchant(g, s, ((Weapon)s).Controller.Hero, "EDR_812e");
					if (last[GameTag.COST_BLOOD] > 0)
						M74.Enchant(g, s, s, "EDR_812e1");
				})
			});
			cards["EDR_812e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });
			cards["EDR_812e1"] = new CardDef(new Power { Enchant = new Enchant(new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1)) });

			Minions(cards);
		}

		private static void Minions(IDictionary<string, CardDef> cards)
		{
			// [CATA_EVENT_401] Tunneling Geomancer - Prepare. Spell Damage +1.
			// The Prepare action is PrepareMechanics; the card carries its tag only.
			cards["CATA_EVENT_401"] = new CardDef();

			// [CORE_TTN_843] Eredar Deceptor - Whenever you draw a card, summon a 1/1 Demon with Rush.
			cards["CORE_TTN_843"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DRAW)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) => M85.Summon(g, c, s, Cards.FromId("TTN_843t1")))
				}
			});
			cards["TTN_843t1"] = new CardDef();

			// [END_008] Enduring Roach - After you use your Hero Power, refresh 2 Mana Crystals.
			cards["END_008"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.INSPIRE)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) => c.UsedMana = Math.Max(0, c.UsedMana - 2))
				}
			});

			// [CATA_999] Earthen Drake - At the end of your turn, deal 4 damage to the enemy hero.
			cards["CATA_999"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) => M86.Hit(s, c.Opponent.Hero, 4))
				}
			});

			// [FIR_959] Fyrakk the Blazing - Immune to Fire spells (Character.TakeDamage asks M86.ImmuneTo).
			// Battlecry: Cast 15 Mana worth of Fire spells at random enemies.
			cards["FIR_959"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int budget = 15;
					for (int guard = 0; guard < 40 && budget > 0; guard++)
					{
						Card spell = M63.RandomCard(g, p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == M86.FireSchool &&
							p.Cost <= budget && p.Implemented && !p.IsSecret && !p.IsQuest);
						if (spell == null) break;
						budget -= Math.Max(1, spell.Cost);
						M86.CastAtEnemies(g, c, s, spell);
					}
				})
			});

			// [DMF_120] Nazmani Bloodweaver - After you cast a spell, reduce the Cost of a random card in your hand by (1).
			cards["DMF_120"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_CAST)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						IPlayable card = M74.RandomOf(g, c.HandZone.Where(p => p.Cost > 0).ToList());
						if (card != null) M74.Enchant(g, s, card, "DMF_120e2");
					})
				}
			});
			cards["DMF_120e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.ReduceCost(1)) });

			// [DINO_400] Barricade Basher - Whenever you gain Armor, gain +2/+2 and attack a random enemy minion.
			cards["DINO_400"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ARMOR)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					FastExecution = true,
					Condition = new SelfCondition(p => p.Game.CurrentEventData?.EventNumber > 0),
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						var basher = (Minion)s;
						M74.Enchant(g, s, basher, "DINO_400e");
						M85.AttackRandomEnemyMinion(g, c, basher);
					})
				}
			});
			cards["DINO_400e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [CATA_161] Gruesome Nightmare - Battlecry: Give a minion in your hand or battlefield Attack equal to this minion's Attack.
			cards["CATA_161"] = new CardDef(M63.MinionTargetIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable target = t as Minion;
					if (target == null)
						target = M74.RandomOf(g, c.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList());
					M74.Enchant(g, s, target, "CATA_161e", ((Minion)s).AttackDamage);
				})
			});
			cards["CATA_161e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(0)) { UseScriptTag = true } });

			// [TLC_522] Opu the Unseen - Stealth. Battlecry, Combo, and Deathrattle: Cast 'Fan of Knives'.
			ISimpleTask fan = new CustomTask((g, c, s, t, st) => M69.Recast(g, c, s, Cards.FromId("EX1_129"), true));
			cards["TLC_522"] = new CardDef(new Power { PowerTask = fan, ComboTask = ComplexTask.Create(fan, fan), DeathrattleTask = fan });

			// [SCH_717] Keymaster Alabaster - Whenever your opponent draws a card, add a copy to your hand that costs (1).
			cards["SCH_717"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DRAW)
				{
					TriggerSource = TriggerSource.ENEMY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(t is IPlayable drawn)) return;
						IPlayable copy = M64.AddCopy(c, s, drawn.Card);
						if (copy != null) M74.Enchant(g, s, copy, "TOY_806e");
					})
				}
			});

			// [TLC_480] Krog, Crater King - At the end of your turn, set the Attack and Health of all enemy minions to 1.
			cards["TLC_480"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						foreach (Minion m in M85.EnemyMinions(c))
							M74.Enchant(g, s, m, "TLC_480e2");
					})
				}
			});
			cards["TLC_480e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(1)) });

			// [TLC_811] Archaios - Whenever another friendly minion attacks, set its Health equal to this minion's Health.
			cards["TLC_811"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.MINIONS_EXCEPT_SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Minion attacker = g.CurrentEventData?.EventSource as Minion;
						var archaios = (Minion)s;
						if (attacker == null || attacker.Controller != c || attacker is Location || attacker.Zone?.Type != Zone.PLAY)
							return;
						Generic.AddEnchantmentBlock(g, Cards.FromId("TLC_811e"), archaios, attacker, archaios.Health);
					})
				}
			});
			cards["TLC_811e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetMaxHealth(0)) { UseScriptTag = true } });

			// [TOY_100] Gnomelia, S.A.F.E. Pilot - Rush. Also damages minions next to whomever this attacks.
			// Deathrattle: Deal 2 damage to all enemies.
			cards["TOY_100"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(g.CurrentEventData?.EventTarget is Minion victim) || victim is Location) return;
						int attack = ((Minion)s).AttackDamage;
						Minion[] row = M74.Row(victim.Controller);
						int pos = victim.ZonePosition;
						foreach (int i in new[] { pos - 1, pos + 1 })
							if (i >= 0 && i < row.Length && M85.Alive(row[i]))
								M86.Hit(s, row[i], attack);
					})
				},
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (ICharacter enemy in M85.Enemies(c))
						M86.Hit(s, enemy, 2);
				})
			});

			// [CATA_304] Injured Attendant - Lifesteal. Battlecry: Deal 4 damage to this minion.
			cards["CATA_304"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M86.Hit(s, (Minion)s, 4))
			});

			// [WORK_042] Carnivorous Cubicle - Battlecry: Destroy a friendly minion. Summon a copy of it at the end of your turns.
			cards["WORK_042"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion victim = M74.RandomOf(g, M74.Row(c).Where(m => m != s && M85.Alive(m)).ToList());
					if (victim == null) return;
					int asset = victim.Card.AssetId;
					victim.Destroy();
					M74.Enchant(g, s, s, "WORK_042e", asset);
				})
			});
			cards["WORK_042e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						Card card = Cards.FromAssetId(s[GameTag.TAG_SCRIPT_DATA_NUM_1]);
						if (card != null) M85.Summon(g, c, s, card);
					})
				}
			});

			// [TIME_050] Sentient Hourglass - Rush. After this minion survives damage, swap its stats.
			cards["TIME_050"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					Condition = new SelfCondition(p => !((Minion)p).ToBeDestroyed && ((Minion)p).Health > 0),
					SingleTask = new SwapAttackHealthTask(EntityType.SOURCE, "TIME_050e")
				}
			});
			cards["TIME_050e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttack(0), Effects.SetMaxHealth(0)) { UseScriptTag = true } });

			// [TIME_890] Medivh the Hallowed - Fabled. Costs (0) if you control Karazhan. Battlecry: Silence and destroy all other minions.
			cards["TIME_890"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.BoardZone.Any(x => x.Card.Id == "TIME_890t2") ? p.Card.Cost : 0),
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion m in M86.AllMinions(c).Where(m => m != s).ToList())
					{
						m.Silence();
						m.Destroy();
					}
				})
			});

			// [TIME_890t] Atiesh the Greatstaff - Costs (0) if you control Medivh. Double the damage and healing of your spells.
			// The doubling is read where SPELLPOWER_DOUBLE is read (M86.SpellDoubling): a weapon has one Aura slot, and the
			// hand needs it for the cost (HandZone activates only an AdaptiveCostEffect).
			cards["TIME_890t"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.BoardZone.Any(x => x.Card.Id == "TIME_890") ? p.Card.Cost : 0)
			});

			// [TIME_890t2] Karazhan the Sanctum - Costs (0) if you're wielding Atiesh. Summon two random 8-Cost minions.
			L.Untargeted("TIME_890t2");
			cards["TIME_890t2"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p => p.Controller.Hero.Weapon?.Card.Id == "TIME_890t" ? p.Card.Cost : 0),
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
					{
						Card minion = M86.RandomMinion(g, p => p.Cost == 8);
						if (minion != null) M85.Summon(g, c, s, minion);
					}
				})
			});

			// [CORE_CATA_002] Calia Menethil - Battlecry: Resurrect your highest-Cost minion that died this game.
			cards["CORE_CATA_002"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> dead = c.GraveyardZone.Where(p => p is Minion && !(p is Location)).ToList();
					if (dead.Count == 0) return;
					int top = dead.Max(p => p.Card.Cost);
					IPlayable pick = M74.RandomOf(g, dead.Where(p => p.Card.Cost == top).ToList());
					M85.Summon(g, c, s, pick.Card);
				})
			});

			// [TIME_705] Krona, Keeper of Eons - Taunt. Battlecry: Set the Costs of the bottom 5 cards of your deck to (1).
			cards["TIME_705"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable card in c.DeckZone.Take(5).ToList())
						M74.Enchant(g, s, card, "TOY_806e");
				})
			});

			// [CORE_NX2_028] Hookfist-3000 - After your hero attacks, gain 4 Armor and draw a card.
			cards["CORE_NX2_028"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = ComplexTask.Create(new ArmorTask(4), new DrawTask())
				}
			});

			// [BAR_080] Shadow Hunter Vol'jin - Battlecry: Choose a minion. Swap it with a random one in its owner's hand.
			cards["BAR_080"] = new CardDef(M63.MinionTargetIfAvailable, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target) || target is Location) return;
					Controller owner = target.Controller;
					IPlayable inHand = M74.RandomOf(g, owner.HandZone.Where(p => p.Card.Type == CardType.MINION).ToList());
					if (inHand == null) return;
					int pos = target.ZonePosition;
					Card boardCard = target.Card, handCard = inHand.Card;
					Generic.RemoveFromZone.Invoke(owner, inHand);
					target.Destroy();
					g.DeathProcessingAndAuraUpdate();
					M85.AddToHand(owner, s, boardCard);
					var summoned = (Minion)Entity.FromCard(owner, handCard, new EntityData { { GameTag.ZONE, (int)Zone.PLAY } });
					Generic.SummonBlock.Invoke(g, summoned, Math.Min(pos, owner.BoardZone.Count), s);
				})
			});

			// [CATA_300] The Black Blood - Colossal +3. After you restore Health to a character, attack a random enemy minion.
			cards["CATA_300"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.HEAL)
				{
					TriggerSource = TriggerSource.FRIENDLY_EVENT_SOURCE,
					SingleTask = new CustomTask((g, c, s, t, st) => M85.AttackRandomEnemyMinion(g, c, (Minion)s))
				}
			});
			// [CATA_300t1..3] Black Blood's Body - At the end of your turn, restore 3 Health to a random damaged friendly character.
			foreach (string limb in new[] { "CATA_300t1", "CATA_300t2", "CATA_300t3" })
				cards[limb] = new CardDef(new Power
				{
					Trigger = new Trigger(TriggerType.TURN_END)
					{
						TriggerSource = TriggerSource.FRIENDLY,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							ICharacter pick = M74.RandomOf(g, M74.Row(c).Cast<ICharacter>().Append(c.Hero)
								.Where(x => x.Damage > 0 && M85.Alive(x)).ToList());
							if (pick != null) pick.TakeHeal((IPlayable)s, 3);
						})
					}
				});

			// [TIME_431] Amber Priestess - Taunt. Battlecry: Restore Health to a character equal to this minion's Health.
			cards["TIME_431"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 } }, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is ICharacter target) target.TakeHeal((IPlayable)s, ((Minion)s).Health);
				})
			});

			// [TOY_806] Sky Mother Aviana - Battlecry: Shuffle 10 random Legendary minions into your deck. They cost (1).
			cards["TOY_806"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 10; i++)
					{
						Card card = M86.RandomMinion(g, p => p.Rarity == Rarity.LEGENDARY);
						if (card == null) break;
						IPlayable entity = Entity.FromCard(c, card, new EntityData { { GameTag.DISPLAYED_CREATOR, s.Id } });
						Generic.ShuffleIntoDeck.Invoke(c, (IPlayable)s, entity);
						M74.Enchant(g, s, entity, "TOY_806e");
					}
				})
			});
			cards["TOY_806e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(1)) });

			// [CATA_488] Vulcanos - Colossal +2. At the end of your turn, deal 3 damage to all other minions.
			cards["CATA_488"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						foreach (Minion m in M86.AllMinions(c).Where(m => m != s).ToList())
							M86.Hit(s, m, 3);
					})
				}
			});
			// [CATA_488t/t2] Plume of Vulcanos - Whenever this takes damage, get a random Fire spell. It costs (3) less.
			foreach (string plume in new[] { "CATA_488t", "CATA_488t2" })
				cards[plume] = new CardDef(new Power
				{
					Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
					{
						TriggerSource = TriggerSource.SELF,
						SingleTask = new CustomTask((g, c, s, t, st) =>
						{
							Card spell = M63.RandomCard(g, p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == M86.FireSchool &&
								p.Implemented);
							IPlayable copy = M64.AddCopy(c, s, spell);
							if (copy != null) M85.ReduceCost(g, s, copy, 3);
						})
					}
				});

			// [CATA_153] Al'Akir, Lord of Storms - Colossal +2, Rush, Windfury. Battlecry: Get 2 minions with Cost equal to
			// this minion's Attack. They cost (1).
			cards["CATA_153"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int cost = ((Minion)s).AttackDamage;
					for (int i = 0; i < 2; i++)
					{
						Card card = M86.RandomMinion(g, p => p.Cost == cost && p[GameTag.COLOSSAL] == 0);
						IPlayable copy = M64.AddCopy(c, s, card);
						if (copy != null) M74.Enchant(g, s, copy, "TOY_806e");
					}
				})
			});
			// [CATA_153t/t1] Charged Hand of Al'Akir - Adjacent minions have +N Attack. N is the Herald level when the Hand is
			// summoned (recorded games, 10 of 11 games: +1 with 0-1 Heralds before, +2 with 2-3, +4 with 4 and more),
			// the same level as the Soldiers of. Heralds after the summon do not change N here (not checked against replays).
			foreach (string hand in new[] { "CATA_153t", "CATA_153t1" })
				cards[hand] = new CardDef(new Power
				{
					Aura = new AdjacentAura("CATA_153e", owner => Herald.Level(Herald.Heralds(owner.Controller)))
				});

			// [END_013] Brutish Endmaw - Battlecry: Discover a 1-Cost minion with a Dark Gift.
			cards["END_013"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					M64.DiscoverWithDarkGift(g, c, s, M64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.Cost == 1)))
			});

			// [TIME_706] The Fins Beyond Time - Battlecry: Replace your hand with your starting hand. Swap back at the end of your turn.
			cards["TIME_706"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable card in c.HandZone.ToList())
					{
						c.HandZone.Remove(card);
						card[M86.StashedTurn] = g.Turn;
						c.SetasideZone.Add(card);
					}
					foreach (Card card in c.StartingHandWithCoin)
						M63.AddToHand(c, s, card);
					Generic.AddEnchantmentBlock(g, Cards.FromId("TIME_706e3"), (IPlayable)s, c);
				})
			});
			cards["TIME_706e3"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						foreach (IPlayable card in c.HandZone.ToList())
						{
							Generic.RemoveFromZone.Invoke(c, card);
							// An Echo copy made meanwhile leaves with this hand; Game.MainCleanUp must not look for it (seed 1829).
							g.GhostlyCards.Remove(card.Id);
						}
						foreach (IPlayable card in c.SetasideZone.Where(p => p[M86.StashedTurn] == g.Turn).ToList())
						{
							c.SetasideZone.Remove(card);
							card[M86.StashedTurn] = 0;
							// Cards given meanwhile (Proto-Pandaren on the board) can fill the hand: the rest burns, as any
							// card that enters a full hand (Regression: ).
							if (c.HandZone.IsFull)
								c.GraveyardZone.Add(card);
							else
								c.HandZone.Add(card);
						}
						((Enchantment)s).Remove();
					})
				}
			});

			// [TIME_618] Husk, Eternal Reaper - Battlecry: Give your hero "Deathrattle: Spend up to 20 Corpses to resurrect with
			// that much Health." (Game.cs asks M86.ReviveHeroes before a dead hero ends the game.)
			cards["TIME_618"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => M74.Enchant(g, s, c.Hero, "TIME_618e"))
			});
		}
	}
}
