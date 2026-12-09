// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using P63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using P64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using P65 = SabberStoneCore.CardSets.Standard.BonusMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Rewind cards. The Keep/Rewind choice and the replay from the snapshot are in
	/// <see cref="RewindMechanics"/>; a card here only says what it does once.
	/// </summary>
	internal static class RewindCardsGen
	{
		internal static IPlayable AddToHand(Controller c, IEntity source, Card card)
		{
			if (card == null || c.HandZone.IsFull)
				return null;
			IPlayable entity = Entity.FromCard(c, card);
			entity[GameTag.DISPLAYED_CREATOR] = source.Id;
			Generic.AddHandPhase.Invoke(c, entity);
			return entity.Zone?.Type == Zone.HAND ? entity : null;
		}

		/// <summary>Discover from <paramref name="filter"/> over the whole native pool, picked card to hand.</summary>
		internal static void DiscoverAny(Game g, Controller c, IEntity source, System.Func<Card, bool> filter)
		{
			Card[] choices = P64.DiscoverChoices(g, c, filter, anyClass: true);
			if (choices.Length > 0)
				Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.HAND, choices, null);
		}

		private static bool IsLegendaryMinion(Card p) => p.Type == CardType.MINION && p.Rarity == Rarity.LEGENDARY;

		private const int HolySpellSchool = 5, NatureSpellSchool = 4;

		// one instance: CastRandomSpellTask caches its pool by the condition delegate and the format
		private static readonly System.Func<Card, bool> NatureSpell =
			p => p[GameTag.SPELL_SCHOOL] == NatureSpellSchool && !p.IsQuest;

		/// <summary>A minion summoned to the right; null when there is no card, no room or it did not stay.</summary>
		private static Minion SummonMinion(Game g, Controller c, IEntity source, Card card)
		{
			if (card == null || c.BoardZone.IsFull)
				return null;
			var minion = (Minion)Entity.FromCard(c, card, new EntityData
			{
				{ GameTag.ZONE, (int)Zone.PLAY },
				{ GameTag.DISPLAYED_CREATOR, source.Id }
			});
			Generic.SummonBlock.Invoke(g, minion, -1, source);
			return minion.Zone?.Type == Zone.PLAY ? minion : null;
		}

		/// <summary>Both players, the caster first, discard a random card from hand.</summary>
		private static void DiscardRandom(Game g, Controller c)
		{
			foreach (Controller who in new[] { c, c.Opponent })
			{
				if (who.HandZone.IsEmpty)
					continue;
				g.OnRandomHappened(true);
				Generic.DiscardBlock.Invoke(who, who.HandZone[g.Random.Next(who.HandZone.Count)]);
			}
		}

		/// <summary>Summons random minions of the native pool, each costing at most what is left, until <paramref name="mana"/> is spent or the board is full.</summary>
		private static void SummonManaWorth(Game g, Controller c, IEntity source, int mana)
		{
			while (mana > 0 && !c.BoardZone.IsFull)
			{
				int left = mana;
				Minion minion = SummonMinion(g, c, source, P63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost <= left));
				if (minion == null)
					return;
				mana -= minion.Card.Cost;
			}
		}

		/// <summary>Both players equip a random weapon, the caster's first; the caster's one gets +1/+1 (TIME_034e).</summary>
		private static void EquipRandomWeapons(Game g, Controller c, IEntity source)
		{
			foreach (Controller who in new[] { c, c.Opponent })
			{
				Card weapon = P63.RandomCard(g, p => p.Type == CardType.WEAPON);
				if (weapon == null)
					continue;
				new WeaponTask(weapon.Id, who != c).Process(g, c, source, null);
				if (who == c && c.Hero.Weapon != null)
					Generic.AddEnchantmentBlock(g, Cards.FromId("TIME_034e"), (IPlayable)source, c.Hero.Weapon);
			}
		}

		/// <summary>The minion attacks a random enemy character (Taunt is not looked at: no replay shows it).</summary>
		private static void AttackRandomEnemy(Game g, Controller c, Minion attacker)
		{
			List<ICharacter> enemies = c.Opponent.BoardZone.Cast<ICharacter>().Append(c.Opponent.Hero)
				.Where(e => !e.IsDead && !e.ToBeDestroyed && !e.Card.Untouchable).ToList();
			if (enemies.Count == 0 || attacker.IsDead)
				return;
			g.OnRandomHappened(true);
			ICharacter defender = enemies[g.Random.Next(enemies.Count)];
			EventMetaData outer = g.CurrentEventData;
			Generic.AttackBlock.Invoke(c, attacker, defender, true, false);
			c.NumOptionsPlayedThisTurn--;
			g.CurrentEventData = outer;
		}

		/// <summary>Raptor Herald (both printings): Discover a Beast with a Dark Gift; with Kindred it costs (1) less.</summary>
		private static CardDef RaptorHerald => new CardDef(new Power
		{
			PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				int kindred = P64.KindredCount(c, ((IPlayable)s).Card);
				P64.DiscoverWithDarkGift(g, c, s,
					P64.DiscoverChoices(g, c, p => p.Type == CardType.MINION && p.IsRace(Race.BEAST)),
					(g2, c2, s2, picked, choice) =>
					{
						if (picked.Zone == c2.HandZone)
							for (int i = 0; i < kindred; i++)
								Effects.ReduceCost(1).ApplyTo(picked);
					});
			})
		});

		/// <summary>Mister Clocksworth and its versions with fewer Rewinds: summon 2 random Legendary minions.</summary>
		private static CardDef Clocksworth => new CardDef(new Power
		{
			PowerTask = new CustomTask((g, c, s, t, st) =>
			{
				for (int i = 0; i < 2; i++)
					P63.Summon(g, c, s, P63.RandomCard(g, IsLegendaryMinion));
			})
		});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [TIME_000ta] Keep Timeline / [TIME_000tb] Rewind Timeline - the two options, handled by RewindMechanics.
			cards[RewindMechanics.KeepId] = new CardDef();
			cards[RewindMechanics.RewindId] = new CardDef();

			// [TIME_000] Semi-Stable Portal - Rewind. Add a random minion to your hand. It costs (3) less.
			// Replay: the minion gets Cost - 3 (GBL_004e); the engine applies the same reduction as an effect.
			cards["TIME_000"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable minion = AddToHand(c, s, P63.RandomCard(g, p => p.Type == CardType.MINION));
					if (minion != null)
						Effects.ReduceCost(3).ApplyTo(minion);
				})
			});

			// [TIME_441] Aeon Rend - Rewind. Deal 4 damage to two random enemies.
			cards["TIME_441"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.DamageRandomTargets(2, EntityType.ENEMIES, 4, true)
			});

			// [TIME_038] Mister Clocksworth - Rewind, Rewind, Rewind. Battlecry: Summon 2 random Legendary minions.
			// Each Rewind plays the next version (t1, t2: one Rewind less; t3: none), see RewindMechanics.
			cards["TIME_038"] = Clocksworth;
			cards["TIME_038t1"] = Clocksworth;
			cards["TIME_038t2"] = Clocksworth;
			cards["TIME_038t3"] = Clocksworth;

			// [TIME_EVENT_999] Sands of Time - Rewind. Discover a spell from ANY class. (Or just your class after you Rewind!)
			cards["TIME_EVENT_999"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => DiscoverAny(g, c, s, p => p.Type == CardType.SPELL))
			});
			// [TIME_EVENT_999t] Sands of Time - Discover a spell from YOUR class (played instead after a Rewind).
			cards["TIME_EVENT_999t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					DiscoverAny(g, c, s, p => p.Type == CardType.SPELL && p.Class == c.HeroClass))
			});

			// [TIME_001] Chrono Daggers - Rewind. Throw 3 knives at random enemies that deal $2 damage each.
			// Replays: three separate throws, each at a random enemy character (the hero can be hit twice).
			cards["TIME_001"] = new CardDef(new Power
			{
				PowerTask = new EnqueueTask(3, ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 2, true))
			});

			// [TIME_002] Aeon Wizard - Rewind. Battlecry: Get 2 random spells from your class.
			cards["TIME_002"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
						AddToHand(c, s, P63.RandomCard(g, p => p.Type == CardType.SPELL && p.Class == c.HeroClass));
				})
			});

			// [TIME_003] Portal Vanguard - Rewind. Battlecry: Draw a random minion. Give it +2/+2.
			// Replay: the minion comes from the deck (a draw), then gets the enchantment.
			cards["TIME_003"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					ComplexTask.DrawFromDeck(1, SelfCondition.IsMinion),
					new AddEnchantmentTask("TIME_003e", EntityType.STACK))
			});
			cards["TIME_003e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [TIME_004] Conflux Crasher - Rewind. Battlecry: Deal 7 damage to a random enemy.
			cards["TIME_004"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.DamageRandomTargets(1, EntityType.ENEMIES, 7)
			});

			// [TIME_008] Bygone Doomspeaker - Rewind. Battlecry: Both players discard a random card.
			// Replay: one effect, the caster's card goes first (its discard trigger resolves before the other's).
			cards["TIME_008"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => DiscardRandom(g, c))
			});

			// [TIME_014] Instant Multiverse - Rewind. Summon 12 Mana worth of random minions. Overload: (3)
			// Assumption (no replay): minions come one by one from the native pool, each costing at most what is left.
			cards["TIME_014"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => SummonManaWorth(g, c, s, 12))
			});

			// [TIME_018] Mend the Timeline - Rewind. Get 2 random Holy spells. Restore Health to your hero equal to their Costs.
			// Assumption (no replay): one heal for the sum of the Costs of the spells that reached the hand.
			cards["TIME_018"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var added = new List<IPlayable>();
					for (int i = 0; i < 2; i++)
					{
						IPlayable spell = AddToHand(c, s, P63.RandomCard(g, p => p.Type == CardType.SPELL && p[GameTag.SPELL_SCHOOL] == HolySpellSchool));
						if (spell != null) added.Add(spell);
					}
					int heal = added.Sum(spell => spell.Cost);
					if (heal > 0)
						c.Hero.TakeHeal((IPlayable)s, heal);
				})
			});

			// [TIME_033] Druid of Regrowth - Rewind. Battlecry: Cast 2 random Nature spells.
			cards["TIME_033"] = new CardDef(new Power
			{
				PowerTask = new EnqueueTask(2, new CastRandomSpellTask(NatureSpell))
			});

			// [TIME_034] Stadium Announcer - Rewind. Battlecry: Both players equip a random weapon. Give yours +1/+1.
			// Replay: the caster's weapon is created first and gets TIME_034e (+1 Attack).
			cards["TIME_034"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => EquipRandomWeapons(g, c, s))
			});
			cards["TIME_034e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(1), new Effect(GameTag.DURABILITY, EffectOperator.ADD, 1))
			});

			// [TIME_035] Time Machine - Taunt. Deathrattle: Get a random Rewind card. (Not a Rewind card itself.)
			cards["TIME_035"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
					AddToHand(c, s, P63.RandomCard(g, p => p[GameTag.REWIND] != 0)))
			});

			// [TIME_433] Cease to Exist - Rewind. Silence and destroy a random enemy minion.
			cards["TIME_433"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					new IncludeTask(EntityType.OP_MINIONS),
					new FilterStackTask(SelfCondition.IsNotDead),
					new RandomTask(1, EntityType.STACK),
					new SilenceTask(EntityType.STACK),
					new DestroyTask(EntityType.STACK))
			});

			// [TIME_602] Wormhole - Rewind. Summon a random 3-Cost Beast. It attacks a random enemy.
			cards["TIME_602"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion beast = SummonMinion(g, c, s,
						P63.RandomCard(g, p => p.Type == CardType.MINION && p.Cost == 3 && p.IsRace(Race.BEAST)));
					if (beast != null)
						AttackRandomEnemy(g, c, beast);
				})
			});

			// [TIME_610] Shadows of Yesterday - Rewind. Summon four 3/2 Shades. They each gain two random Bonus Effects.
			// Replay: all four are summoned first, then each one gets its own two different effects.
			cards["TIME_610"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var shades = new List<Minion>();
					for (int i = 0; i < 4; i++)
					{
						Minion shade = SummonMinion(g, c, s, Cards.FromId("TIME_610t2"));
						if (shade != null)
							shades.Add(shade);
					}
					foreach (Minion shade in shades)
						P65.GiveRandom(g, shade, 2);
				})
			});

			// [CORE_EDR_004 / CORE_EDR_004_2026] Raptor Herald - Rewind. Battlecry: Discover a Beast with a Dark Gift.
			// Kindred: It costs (1) less. EDR_004 itself was not registered before: this is the first use of the LocationAndEnchantFixture Discover.
			cards["CORE_EDR_004"] = RaptorHerald;
			cards["CORE_EDR_004_2026"] = RaptorHerald;

			// [END_036] Morchie - Your Rewinds keep BOTH potential outcomes. Battlecry: Discover a Rewind card from any class.
			// The aura is checked by RewindMechanics (Morchie on the board, not silenced).
			cards["END_036"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => DiscoverAny(g, c, s, p => p[GameTag.REWIND] != 0))
			});
			cards["END_036e"] = new CardDef();
		}
	}
}
