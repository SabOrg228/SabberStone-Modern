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
	/// <summary>
	/// the nine Prime legendaries of Ashes of Outland. Every root shuffles its Prime token
	/// into its owner's deck on Deathrattle; the tokens carry the 251952 effects. Random pools are the full
	/// format pools (Murlocs, Mage spells), not truncated.
	/// </summary>
	internal static class PrimeCardsGen
	{
		private static readonly Lazy<Card[]> MurlocsStandard = new Lazy<Card[]>(() => Murlocs(FormatType.FT_STANDARD));
		private static readonly Lazy<Card[]> MurlocsWild = new Lazy<Card[]>(() => Murlocs(FormatType.FT_WILD));

		private static Card[] Murlocs(FormatType format) =>
			Cards.FormatTypeCards(format).Where(c => c.Type == CardType.MINION && c.IsRace(Race.MURLOC)).ToArray();

		// one instance: CastRandomSpellTask caches its pool by the condition delegate and the format
		private static readonly Func<Card, bool> MageSpell = c => c.Class == CardClass.MAGE && !c.IsQuest;

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			Roots(cards);
			Primes(cards);
			Deathrattles(cards);
		}

		private static void Roots(IDictionary<string, CardDef> cards)
		{
			foreach (string root in new[] { "BT_019", "BT_028", "BT_109", "BT_123", "BT_136", "BT_197", "BT_210", "BT_713" })
				cards[root] = new CardDef(new Power { DeathrattleTask = new AddCardTo(root + "t", EntityType.DECK) });

			// [BT_309] Kanrethad Ebonlocke - Your Demons cost (1) less. Deathrattle: Shuffle 'Kanrethad Prime' into your deck.
			cards["BT_309"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1)) { Condition = SelfCondition.IsRace(Race.DEMON) },
				DeathrattleTask = new AddCardTo("BT_309t", EntityType.DECK)
			});
		}

		private static void Primes(IDictionary<string, CardDef> cards)
		{
			// [BT_019t] Murgurgle Prime - Divine Shield. Battlecry: Summon 4 random Murlocs. Give them Divine Shield.
			cards["BT_019t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] pool = g.FormatType == FormatType.FT_STANDARD ? MurlocsStandard.Value : MurlocsWild.Value;
					if (pool.Length == 0) return;
					var summoned = new List<Minion>(4);
					for (int i = 0; i < 4 && !c.BoardZone.IsFull; i++)
					{
						g.OnRandomHappened(pool.Length > 1);
						var murloc = (Minion)Entity.FromCard(c, pool[g.Random.Next(pool.Length)]);
						Generic.SummonBlock.Invoke(g, murloc, -1, s);
						summoned.Add(murloc);
					}
					foreach (Minion murloc in summoned)
						if (murloc.Zone == c.BoardZone)
							murloc.HasDivineShield = true;
				})
			});

			// [BT_028t] Solarian Prime - Spell Damage +1. Battlecry: Cast 5 random Mage spells (targets enemies if possible).
			cards["BT_028t"] = new CardDef(new Power
			{
				PowerTask = new EnqueueTask(5, new CastRandomSpellTask(MageSpell, preferEnemyTargets: true))
			});

			// [BT_109t] Vashj Prime - Spell Damage +1. Battlecry: Draw 3 spells. Reduce their Cost by (3).
			cards["BT_109t"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					ComplexTask.DrawFromDeck(3, SelfCondition.IsSpell),
					new ApplyEffectTask(EntityType.STACK, Effects.ReduceCost(3)))
			});

			// [BT_123t] Kargath Prime - Rush. Whenever this attacks and kills a minion, gain 10 Armor.
			cards["BT_123t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.SELF,
					Condition = new SelfCondition(p => p.Game.CurrentEventData?.EventTarget is Minion m && m.ToBeDestroyed),
					SingleTask = new ArmorTask(10)
				}
			});

			// [BT_136t] Msshi'fn Prime - Taunt. Choose One - Summon a 9/9 Fungal Giant with Taunt; or Rush.
			// PowerTask is the Choose Both form (Fandral Staghelm), see Playable.ActivateTask.
			cards["BT_136t"] = new CardDef(new Power { PowerTask = new SummonTask("BT_136tt3", SummonSide.RIGHT) });
			cards["BT_136ta"] = new CardDef(new Power { PowerTask = new SummonTask("BT_136tt", SummonSide.RIGHT) });
			cards["BT_136tb"] = new CardDef(new Power { PowerTask = new SummonTask("BT_136tt2", SummonSide.RIGHT) });
			foreach (string fungal in new[] { "BT_136tt", "BT_136tt2", "BT_136tt3" })
				cards[fungal] = new CardDef();

			// [BT_197t] Reliquary Prime - Taunt, Lifesteal. Elusive on your opponent's turn.
			cards["BT_197t"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.SELF, Effects.CantBeTargetedBySpellsAndHeroPowers)
				{
					Condition = SelfCondition.IsOpTurn,
					Restless = true
				}
			});

			// [BT_210t] Zixor Prime - Rush. Battlecry: Summon 3 copies of this minion.
			cards["BT_210t"] = new CardDef(new Power
			{
				PowerTask = new EnqueueTask(3, new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT))
			});

			// [BT_309t] Kanrethad Prime - Battlecry: Summon 3 friendly Demons that died this game.
			cards["BT_309t"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.SummonRandomMinionThatDied(SelfCondition.IsRace(Race.DEMON), 3)
			});

			// [BT_713t] Akama Prime - Permanently Stealthed. (Attack keeps its Stealth, see Attack.cs.)
			cards["BT_713t"] = new CardDef();
		}

		/// <summary>The Deathrattle family of the same set. "This minion's Attack" is read from the dying
		/// minion, which keeps its stats until it reaches the graveyard (Game death processing).</summary>
		private static void Deathrattles(IDictionary<string, CardDef> cards)
		{
			// [BT_014] Starscryer - Deathrattle: Draw a spell.
			cards["BT_014"] = new CardDef(new Power { DeathrattleTask = ComplexTask.DrawFromDeck(1, SelfCondition.IsSpell) });

			// [BT_025] Libram of Wisdom - Give a minion +1/+1 and "Deathrattle: Add a 'Libram of Wisdom' spell to your hand."
			cards["BT_025"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
				{ PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power { PowerTask = new AddEnchantmentTask("BT_025e", EntityType.TARGET) });
			cards["BT_025e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(1)),
				DeathrattleTask = new AddCardTo("BT_025", EntityType.HAND)
			});

			// [BT_101] Vivid Spores - Give your minions "Deathrattle: Resummon this minion."
			cards["BT_101"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("BT_101e", EntityType.MINIONS) });
			cards["BT_101e"] = new CardDef(new Power { DeathrattleTask = new CopyTask(EntityType.SOURCE, Zone.PLAY) });

			// [BT_126] Teron Gorefiend - Battlecry: Destroy all other friendly minions. Deathrattle: Resummon them with +1/+1.
			// One BT_126e per destroyed minion on Teron holds its card; silencing Teron drops them.
			cards["BT_126"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card construct = Cards.FromId("BT_126e");
					// GetAll skips Dormant minions: they cannot be destroyed (Regression: in ).
					foreach (Minion other in c.BoardZone.GetAll(m => m != s))
					{
						Generic.AddEnchantmentBlock(g, construct, (IPlayable)s, s, entityId: other.Id);
						other.Destroy();
					}
				})
			});
			cards["BT_126e"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					Card card = (t as Enchantment)?.CapturedCard;
					if (card == null || c.BoardZone.IsFull) return;
					var copy = (Minion)Entity.FromCard(c, card);
					Generic.AddEnchantmentBlock(g, Cards.FromId("BT_126e2"), (IPlayable)s, copy);
					Generic.SummonBlock.Invoke(g, copy, -1, s);
				})
			});
			cards["BT_126e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [BT_160] Rustsworn Cultist - Battlecry: Give your other minions "Deathrattle: Summon a 1/1 Demon."
			cards["BT_160"] = new CardDef(new Power { PowerTask = new AddEnchantmentTask("BT_160e", EntityType.MINIONS_NOSOURCE) });
			cards["BT_160e"] = new CardDef(new Power { DeathrattleTask = new SummonTask("BT_160t", SummonSide.DEATHRATTLE) });
			cards["BT_160t"] = new CardDef();

			// [BT_201] Augmented Porcupine - Deathrattle: Deal this minion's Attack damage randomly split among all enemies.
			cards["BT_201"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					new GetGameTagTask(GameTag.ATK, EntityType.SOURCE),
					new EnqueueNumberTask(ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 1)))
			});

			// [BT_202] Helboar - Deathrattle: Give a random Beast in your hand +1/+1.
			cards["BT_202"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					new IncludeTask(EntityType.HAND),
					new FilterStackTask(SelfCondition.IsRace(Race.BEAST)),
					new RandomTask(1, EntityType.STACK),
					new AddEnchantmentTask("BT_202e", EntityType.STACK))
			});
			cards["BT_202e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(1)) });

			// [BT_249] Scrap Golem - Taunt. Deathrattle: Gain Armor equal to this minion's Attack.
			cards["BT_249"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					new GetGameTagTask(GameTag.ATK, EntityType.SOURCE),
					new ArmorTask())
			});

			// [BT_509] Fel Summoner - Deathrattle: Summon a random Demon from your hand.
			cards["BT_509"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					new IncludeTask(EntityType.HAND),
					new FilterStackTask(SelfCondition.IsRace(Race.DEMON)),
					new RandomTask(1, EntityType.STACK),
					new ConditionTask(EntityType.HERO, SelfCondition.IsNotBoardFull),
					new FlagTask(true, ComplexTask.Create(
						new RemoveFromHand(EntityType.STACK),
						new SummonTask(SummonSide.DEATHRATTLE))))
			});

			// [BT_735] Al'ar - Deathrattle: Summon a 0/3 Ashes of Al'ar that resurrects this minion on your next turn.
			cards["BT_735"] = new CardDef(new Power { DeathrattleTask = new SummonTask("BT_735t", SummonSide.DEATHRATTLE) });
			cards["BT_735t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new TransformTask("BT_735", EntityType.SOURCE)
				}
			});
		}
	}
}
