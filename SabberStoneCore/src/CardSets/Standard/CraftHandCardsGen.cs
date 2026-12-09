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
	/// <summary>
	/// craft/custom cards and hand replacement/exchange effects.
	///
	/// The snapshot has the card and choice-token metadata, but the server-side
	/// "craft" evaluator is not part of SabberStone.  The implementation below
	/// keeps the public choice and zone transitions real.  The only deliberate
	/// approximation in this group is ULD_003; all other custom cards use the
	/// snapshot's token pools or a pool reconstructed from replay/native data.
	/// </summary>
	internal static partial class CraftHandCardsGen
	{
		// Card set-local tags.  Keep them outside the shared engine's script-data slots.
		private const GameTag SavedIllucia = (GameTag)90300;
		private const GameTag TemporaryIllucia = (GameTag)90301;
		private const GameTag SavedPassage = (GameTag)90302;
		private const GameTag TemporaryPassage = (GameTag)90303;
		private const GameTag TheotarPicked = (GameTag)90304;
		private const GameTag SavedCraftPart1 = (GameTag)90307;
		private const GameTag ForgedThisGame = (GameTag)90320;
		private const GameTag IgnisCleave = (GameTag)90321;
		private const GameTag EliseTargetMode = (GameTag)90322;

		private static readonly string[] EliseLocations = { "TLC_100t1", "TLC_100t2", "TLC_100t3" };
		private static readonly string[] EliseTier1 =
			{ "TLC_100t11", "TLC_100t12", "TLC_100t13", "TLC_100t14", "TLC_100t15", "TLC_100t16" };
		private static readonly string[] EliseTier5 =
			{ "TLC_100t21", "TLC_100t22", "TLC_100t23", "TLC_100t24", "TLC_100t25", "TLC_100t26", "TLC_100t27" };
		private static readonly string[] EliseTier10 =
			{ "TLC_100t31", "TLC_100t32", "TLC_100t33", "TLC_100t34", "TLC_100t35", "TLC_100t36", "TLC_100t37" };

		private static readonly string[] KazakusOneCostIngredients =
			{ "CFM_621t2", "CFM_621t3", "CFM_621t4", "CFM_621t5", "CFM_621t6", "CFM_621t8", "CFM_621t9", "CFM_621t10", "CFM_621t37" };

		private static readonly string[] IgnisBases = { "TTN_060t", "TTN_060t1", "TTN_060t2" };
		private static readonly string[] IgnisTraits = { "TTN_060t3", "TTN_060t4", "TTN_060t5", "TTN_060t6", "TTN_060t9" };
		private static readonly string[] IgnisSpecials1 = { "TTN_060t7", "TTN_060t8", "TTN_060t10", "TTN_060t12", "TTN_060t13" };
		private static readonly string[] IgnisSpecials5 = { "TTN_060t7t", "TTN_060t8t", "TTN_060t10t", "TTN_060t12t", "TTN_060t13t" };
		private static readonly string[] IgnisSpecials10 = { "TTN_060t7t1", "TTN_060t8t1", "TTN_060t10t1", "TTN_060t12t1", "TTN_060t13t1" };

		private static readonly string[] ZephrysWhitelist =
		{
			// DH
			"BT_921", "BT_235", "BT_495", "BT_512", "BT_740",
			// Druid
			"EX1_178", "EX1_165", "CS2_007", "CS2_009", "CS2_008", "EX1_164", "EX1_160", "CS2_011", "EX1_578", "EX1_158", "NEW1_007", "CS2_012", "CS2_013",
			// Hunter
			"NEW1_031", "DS1_185", "EX1_617", "EX1_536", "EX1_537", "EX1_544", "DS1_188", "DS1_070", "EX1_539", "EX1_543", "DS1_183", "EX1_534", "EX1_538",
			// Mage
			"CS2_025", "CS2_023", "CS2_028", "CS2_029", "CS2_032", "CS2_026", "CS2_022", "EX1_279", "EX1_608", "CS2_033",
			// Paladin
			"EX1_362", "EX1_384", "EX1_355", "CS2_092", "CS2_093", "CS2_088", "CS2_089", "EX1_360", "EX1_354", "EX1_383", "CS2_097",
			// Priest
			"EX1_091", "CS1_112", "CS1_130", "CS1_129", "EX1_195", "EX1_626", "CS1_113", "EX1_198", "CS2_004", "EX1_192", "EX1_334", "EX1_622", "CS2_234", "EX1_197", "EX1_332", "EX1_623", "EX1_339",
			// Rogue
			"CS2_080", "CS2_076", "CS2_072", "EX1_126", "CS2_073", "EX1_613", "EX1_124", "EX1_129", "EX1_581", "EX1_134", "CS2_077",
			// Shaman
			"CS2_046", "EX1_567", "EX1_250", "EX1_245", "CS2_042", "EX1_251", "CS2_037", "EX1_246", "EX1_241", "EX1_238", "EX1_259", "CS2_039", "EX1_587",
			// Warlock
			"CS2_064", "EX1_319", "CS2_062", "EX1_323", "EX1_302", "NEW1_003", "EX1_303", "EX1_309", "EX1_308", "EX1_312", "CS2_065",
			// Warrior
			"CS2_112", "EX1_392", "EX1_407", "CS2_114", "CS2_108", "EX1_411", "CS2_105", "EX1_607", "EX1_606", "EX1_410", "EX1_400",
			// Neutral
			"EX1_066", "EX1_561", "EX1_249", "EX1_005", "EX1_590", "NEW1_025", "EX1_189", "EX1_103", "EX1_059", "NEW1_030", "EX1_093", "NEW1_022", "EX1_564", "NEW1_023", "EX1_558", "EX1_190", "NEW1_017", "CS2_203", "EX1_014", "EX1_096", "EX1_507", "EX1_586", "EX1_186", "NEW1_027", "NEW1_041", "EX1_002", "EX1_043", "EX1_572"
		};

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			AddCraftCards(cards);
			AddHandCards(cards);
			AddZephrys(cards);
		}

		private static CardDef Effect(ISimpleTask task) => new CardDef(new Power { PowerTask = task });

		private static List<IPlayable> DistinctRandom(Game g, IEnumerable<IPlayable> cards, int count)
		{
			List<IPlayable> groups = cards.GroupBy(p => p.Card.Id)
				.Select(group => group.OrderBy(_ => g.Random.Next()).First())
				.ToList();
			if (groups.Count > count)
				groups = groups.OrderBy(_ => g.Random.Next()).Take(count).ToList();
			if (groups.Count > 1)
				g.OnRandomHappened(true);
			return groups;
		}

		private static void MoveToSetaside(Controller c, IPlayable card, GameTag marker, int frame)
		{
			if (card == null)
				return;
			int? modifiedCost = (card as Playable)?._modifiedCost;
			card.Zone?.Remove(card);
			if (card is Playable playable) playable._modifiedCost = modifiedCost;
			c.SetasideZone.Add(card);
			card[marker] = frame;
		}

		private static bool HasDragonInHand(Controller c) =>
			c.HandZone.Any(p => p.Card.IsRace(Race.DRAGON));

		// ------------------------------------------------------------------
		// Craft/custom cards
		// ------------------------------------------------------------------

		private static void AddCraftCards(IDictionary<string, CardDef> cards)
		{
			// VAC_523 Mixologist. The card's current custom-potion UI is not exposed
			// by the simulator. Keep the generated 1-cost entity and use two real
			// Kazakus 1-cost ingredients, so the result is still a playable custom
			// spell rather than a vanilla placeholder.
			cards["VAC_523"] = Effect(new CustomTask((g, c, s, t, st) =>
				CreateMixologistChoices(g, c, s)));
			cards["VAC_523t"] = new CardDef();

			// TLC_100 Elise the Navigator.  The condition is evaluated against the
			// actual starting deck entities, not the mutable deck after mulligan.
			cards["TLC_100"] = Effect(new CustomTask((g, c, s, t, st) =>
			{
				if (StartingDeckHasTenDifferentCosts(c))
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.STACK,
						EliseLocations.Select(Cards.FromId).ToArray(), new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (!(t2 is IPlayable root))
								return;
							string[] tier = root.Card.Id == "TLC_100t1" ? EliseTier1 :
								root.Card.Id == "TLC_100t2" ? EliseTier5 : EliseTier10;
							Card[] offers = RandomCards(g2, tier.Select(Cards.FromId), 7);
							Generic.CreateChoiceCards.Invoke(c2, s2, null, ChoiceType.GENERAL, ChoiceAction.STACK, offers,
								new CustomTask((g3, c3, s3, t3, st3) =>
								{
									if (!(t3 is IPlayable firstEffect))
										return;
									Card[] secondOffers = RandomCards(g3,
										tier.Where(id => id != firstEffect.Card.Id).Select(Cards.FromId), 6);
									Generic.CreateChoiceCards.Invoke(c3, s3, null, ChoiceType.GENERAL, ChoiceAction.STACK,
										secondOffers, new CustomTask((g4, c4, s4, t4, st4) =>
										{
											if (!(t4 is IPlayable secondEffect) || c4.HandZone.IsFull)
												return;
											Card location = CreateEliseLocation(root.Card, firstEffect.Card, secondEffect.Card);
											Generic.AddHandPhase.Invoke(c4, Entity.FromCard(c4, location,
												new EntityData { { GameTag.DISPLAYED_CREATOR, s4.Id } }));
										}));
								}));
						}));
			}));
			foreach (string root in EliseLocations)
				cards[root] = new CardDef();

			// TTN_751 Ignis.  ForgeCard records the unlock on the controller, so the
			// condition remains true even if the forged card is subsequently played,
			// transformed, or lost.  The three native craft stages are
			// base weapon, trait, and tiered special.
			cards["TTN_751"] = Effect(new CustomTask((g, c, s, t, st) =>
				CreateIgnisChoices(g, c, s)));
		}

		private static bool StartingDeckHasTenDifferentCosts(Controller c)
		{
			HashSet<int> costs = new HashSet<int>();
			foreach (int id in c.StartingDeckIds)
				if (c.Game.IdEntityDic.TryGetValue(id, out IPlayable card))
					costs.Add(card.Card.Cost);
			return costs.Count >= 10;
		}

		private static Card[] RandomCards(Game g, IEnumerable<Card> cards, int count)
		{
			List<Card> pool = cards.Where(card => card != null)
				.GroupBy(card => card.Id)
				.Select(group => group.First())
				.OrderBy(_ => g.Random.Next())
				.Take(count)
				.ToList();
			if (pool.Count > 1)
				g.OnRandomHappened(true);
			return pool.ToArray();
		}

		private static void CreateMixologistChoices(Game g, Controller c, IEntity source)
		{
			Card[] firstOffers = RandomCards(g, KazakusOneCostIngredients.Select(Cards.FromId), 3);
			if (firstOffers.Length == 0)
				return;
			Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
				firstOffers, new CustomTask((g2, c2, s2, t2, st2) =>
				{
					if (!(t2 is IPlayable firstOption))
						return;
					Card[] secondOffers = RandomCards(g2,
						KazakusOneCostIngredients.Where(id => id != firstOption.Card.Id).Select(Cards.FromId), 3);
					if (secondOffers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c2, s2, null, ChoiceType.GENERAL, ChoiceAction.STACK,
						secondOffers, new CustomTask((g3, c3, s3, t3, st3) =>
						{
							if (!(t3 is IPlayable secondOption) || c3.HandZone.IsFull)
								return;
							Card baseCard = Cards.FromId("VAC_523t");
							Card first = firstOption.Card;
							Card second = secondOption.Card;
							Card potion = Card.CreateKazakusPotion(in baseCard, in first, in second, false);
							Generic.AddHandPhase.Invoke(c3, Entity.FromCard(c3, potion,
								new EntityData { { GameTag.DISPLAYED_CREATOR, s3.Id } }));
						}));
				}));
		}

		private static Card CreateEliseLocation(Card root, Card firstEffect, Card secondEffect)
		{
			Dictionary<GameTag, int> tags = new Dictionary<GameTag, int>(root.Tags);
			foreach (KeyValuePair<GameTag, int> tag in firstEffect.Tags.Concat(secondEffect.Tags))
				if (tag.Key != GameTag.CARDTYPE && tag.Key != GameTag.COST)
					tags[tag.Key] = tag.Value;
			tags[GameTag.CARDTYPE] = (int)CardType.LOCATION;
			tags[GameTag.COST] = root.Cost;
			tags[GameTag.DURABILITY] = root[GameTag.DURABILITY];
			tags[GameTag.MODULAR_ENTITY_PART_1] = firstEffect.AssetId;
			tags[GameTag.MODULAR_ENTITY_PART_2] = secondEffect.AssetId;
			tags[EliseTargetMode] = IsEliseRadiant(firstEffect.Id) || IsEliseRadiant(secondEffect.Id) ? 2 : 1;
			List<Tag> rawTags = tags.Select(tag => new Tag(tag.Key, tag.Value)).ToList();
			rawTags.Add(new Tag(GameTag.CARDNAME, root.Name));
			rawTags.Add(new Tag(GameTag.CARDTEXT, (firstEffect.Text ?? string.Empty) + "\n" + (secondEffect.Text ?? string.Empty)));
			Dictionary<GameTag, int> refTagValues = new Dictionary<GameTag, int>(root.RefTags ?? new Dictionary<GameTag, int>());
			foreach (KeyValuePair<GameTag, int> tag in firstEffect.RefTags ?? new Dictionary<GameTag, int>())
				refTagValues[tag.Key] = tag.Value;
			foreach (KeyValuePair<GameTag, int> tag in secondEffect.RefTags ?? new Dictionary<GameTag, int>())
				refTagValues[tag.Key] = tag.Value;
			Tag[] refTags = refTagValues
				.Select(tag => new Tag(tag.Key, tag.Value)).ToArray();
			Card location = new Card(root.Id, root.AssetId, rawTags.ToArray(),
				new Dictionary<PlayReq, int>(), root.Entourage ?? Array.Empty<string>(), refTags)
			{
				Implemented = true,
				Power = ElisePower(firstEffect.Id, secondEffect.Id)
			};

			return location;
		}

		private static bool IsEliseRadiant(string id) =>
			id == "TLC_100t17" || id == "TLC_100t27" || id == "TLC_100t37";

		private static int EliseAmount(string id)
		{
			int code = EliseEffectCode(id);
			int tier = code / 10;
			int effect = code % 10;
			if (tier < 1 || tier > 3 || effect < 1 || effect > 7)
				return 1;
			int[][] values =
			{
				new[] { 1, 3, 5 },
				new[] { 1, 2, 4 },
				new[] { 1, 4, 7 },
				new[] { 1, 2, 4 },
				new[] { 1, 2, 4 },
				new[] { 3, 6, 12 },
				new[] { 1, 3, 5 }
			};
			return values[effect - 1][tier - 1];
		}

		private static int EliseEffectCode(string id)
		{
			int marker = id.LastIndexOf('t');
			return marker < 0 || !int.TryParse(id.Substring(marker + 1), out int code) ? 0 : code;
		}

		private static Power ElisePower(string firstId, string secondId) =>
			CompositePower(EliseSinglePower(firstId), EliseSinglePower(secondId));

		private static Power EliseSinglePower(string id)
		{
			Power power = new Power();
			int effect = EliseEffectCode(id) % 10;
			int amount = EliseAmount(id);
			if (effect == 1)
				power.DeathrattleTask = new DamageTask(amount, EntityType.ENEMIES);
			else if (effect == 2)
				power.PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card enchantment = Cards.FromId("TLC_100t12e").Clone();
					enchantment.Implemented = true;
					enchantment.Power = new Power
					{
						Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.SPELLPOWER, EffectOperator.ADD, amount))
						{
							// CAST_SPELL fires in PlayCard before the spell's PowerTask.  The
							// bonus therefore has to survive that event and be removed only
							// after the spell has resolved.
							RemoveTrigger = (TriggerType.TURN_END, null)
						},
						Trigger = new Trigger(TriggerType.AFTER_CAST)
						{
							SingleTask = RemoveEnchantmentTask.Task
						}
					};
					if (s is IPlayable playable)
						Generic.AddEnchantmentBlock(g, enchantment, playable, c);
				});
			else if (effect == 3)
				power.PowerTask = new DiscoverTask(cardType: CardType.SPELL, cardClass: CardClass.INVALID,
					choiceAction: ChoiceAction.HAND,
					afterDiscoverTask: new CustomTask((g, c, s, t, st) =>
					{
						if (t != null)
							Effects.ReduceCost(amount).ApplyTo(t);
					}));
			else if (effect == 4)
				power.PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion minion in c.BoardZone)
						Effects.Attack_N(amount).ApplyTo(minion, true);
					Effects.Attack_N(amount).ApplyTo(c.Hero, true);
				});
			else if (effect == 5)
				power.PowerTask = new CustomTask((g, c, s, t, st) => SummonEliseRaptors(g, c, s, amount));
			else if (effect == 6)
				power.PowerTask = new ArmorTask(amount);
			else if (IsEliseRadiant(id))
				power.PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target) || target.Controller != c || c.BoardZone.IsFull)
						return;
					if (Generic.Copy(c, s, target, Zone.PLAY, summon: false) is Minion copy)
					{
						copy.AttackDamage = amount;
						copy.Health = amount;
						Generic.SummonBlock.Invoke(g, copy, -1, s);
					}
				});
			return power;
		}

		private static void SummonEliseRaptors(Game g, Controller c, IEntity source, int amount)
		{
			Card raptor = Cards.FromId("CS2_172").Clone();
			raptor.Name = "Raptor";
			raptor.Text = "<b>Rush</b>";
			raptor.Tags[GameTag.ATK] = 2;
			raptor.Tags[GameTag.HEALTH] = 1;
			raptor.Tags[GameTag.CARDRACE] = (int)Race.BEAST;
			raptor.Tags[GameTag.RUSH] = 1;
			raptor.Implemented = true;
			for (int i = 0; i < amount && !c.BoardZone.IsFull; i++)
				Generic.SummonBlock.Invoke(g, Entity.FromCard(c, raptor) as Minion, -1, source);
		}

		private static Power CompositePower(Power first, Power second)
		{
			if (first == null && second == null)
				return null;
			Power result = new Power
			{
				PowerTask = CombineTasks(first?.PowerTask, second?.PowerTask),
				DeathrattleTask = CombineTasks(first?.DeathrattleTask, second?.DeathrattleTask),
				Trigger = first?.Trigger ?? second?.Trigger,
				Aura = first?.Aura ?? second?.Aura,
				Enchant = first?.Enchant ?? second?.Enchant
			};
			return result;
		}

		private static ISimpleTask CombineTasks(ISimpleTask first, ISimpleTask second)
		{
			if (first == null) return second;
			if (second == null) return first;
			return ComplexTask.Create(first, second);
		}

		private static void CreateIgnisChoices(Game g, Controller c, IEntity source)
		{
			if (!HasForgedCard(c) || c.HandZone.IsFull)
				return;
			Card[] bases = IgnisBases.Select(Cards.FromId).ToArray();
			Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.STACK, bases,
				new CustomTask((g2, c2, s2, t2, st2) =>
				{
					if (!(t2 is IPlayable baseOption))
						return;
					s2[SavedCraftPart1] = baseOption.Card.AssetId;
					Card[] traits = RandomCards(g2, IgnisTraits.Select(Cards.FromId), 3);
					Generic.CreateChoiceCards.Invoke(c2, s2, null, ChoiceType.GENERAL, ChoiceAction.STACK, traits,
						new CustomTask((g3, c3, s3, t3, st3) =>
						{
							if (!(t3 is IPlayable trait))
								return;
							Card baseCard = Cards.FromAssetId(s3[SavedCraftPart1]);
							if (baseCard == null)
								return;
							string[] specials = baseCard.Cost <= 1 ? IgnisSpecials1 : baseCard.Cost <= 5 ? IgnisSpecials5 : IgnisSpecials10;
							Card[] specialOffers = RandomCards(g3, specials.Select(Cards.FromId), 3);
							Generic.CreateChoiceCards.Invoke(c3, s3, null, ChoiceType.GENERAL, ChoiceAction.STACK, specialOffers,
								new CustomTask((g4, c4, s4, t4, st4) =>
								{
									if (t4 is IPlayable special && !c4.HandZone.IsFull)
									{
										Card creation = CreateIgnisWeapon(baseCard, trait.Card, special.Card);
										Generic.AddHandPhase.Invoke(c4, Entity.FromCard(c4, creation,
											new EntityData { { GameTag.DISPLAYED_CREATOR, s4.Id } }));
									}
									s4.NativeTags.Remove(SavedCraftPart1);
								}));
						}));
				}));
		}

		private static Card CreateIgnisWeapon(Card baseCard, Card trait, Card special)
		{
			Card creation = baseCard.Clone();
			creation.Name = "Ignis's Creation";
			creation.Text = (trait.Text ?? string.Empty) + "\n" + (special.Text ?? string.Empty);
			creation.Tags[GameTag.MODULAR_ENTITY_PART_1] = trait.AssetId;
			creation.Tags[GameTag.MODULAR_ENTITY_PART_2] = special.AssetId;
			creation.Implemented = true;
			Power power = new Power();
			List<ISimpleTask> afterAttack = new List<ISimpleTask>();
			if (trait.Id == "TTN_060t3") creation.Tags[GameTag.POISONOUS] = 1;
			if (trait.Id == "TTN_060t4") creation.Tags[GameTag.LIFESTEAL] = 1;
			if (trait.Id == "TTN_060t5") creation.Tags[GameTag.WINDFURY] = 1;
			if (trait.Id == "TTN_060t9") creation.Tags[GameTag.IMMUNE_WHILE_ATTACKING] = 1;
			if (trait.Id == "TTN_060t6")
				creation.Tags[IgnisCleave] = 1;

			int value = baseCard.Cost <= 1 ? 1 : baseCard.Cost <= 5 ? 2 : 4;
			if (special.Id.StartsWith("TTN_060t7", StringComparison.Ordinal))
			{
				power.DeathrattleTask = new DamageTask(value, EntityType.ENEMIES);
				creation.Tags[GameTag.DEATHRATTLE] = 1;
				creation.Deathrattle = true;
			}
			else if (special.Id.StartsWith("TTN_060t8", StringComparison.Ordinal))
				afterAttack.Add(new ArmorTask(value * 2));
			else if (special.Id.StartsWith("TTN_060t10", StringComparison.Ordinal))
				afterAttack.Add(ComplexTask.SummonRandomMinion(GameTag.COST, value * 2));
			else if (special.Id.StartsWith("TTN_060t12", StringComparison.Ordinal))
			{
				int damage = value == 4 ? 6 : value * 2;
				power.PowerTask = new DamageTask(damage, EntityType.TARGET);
				creation.Tags[GameTag.BATTLECRY] = 1;
				creation.SetPlayRequirements(new Dictionary<PlayReq, int>
				{
					{ PlayReq.REQ_TARGET_IF_AVAILABLE, 0 }
				});
			}
			else if (special.Id.StartsWith("TTN_060t13", StringComparison.Ordinal))
				afterAttack.Add(new DrawTask(value == 4 ? 3 : value));
			if (afterAttack.Count > 0)
				power.Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = ComplexTask.Create(afterAttack.ToArray())
				};
			creation.Power = power;
			return creation;
		}

		private static bool HasForgedCard(Controller c)
			=> c[ForgedThisGame] > 0;

		// ------------------------------------------------------------------
		// Hand replacement/exchange cards
		// ------------------------------------------------------------------

		private static void AddHandCards(IDictionary<string, CardDef> cards)
		{
			// REV_238 Theotar. STACK choices select the original hand entities via
			// LINKED_ENTITY, avoiding an accidental third copy in the player's hand.
			cards["REV_238"] = Effect(new CustomTask((g, c, s, t, st) =>
			{
				List<IPlayable> own = DistinctRandom(g, c.HandZone, 3);
				List<IPlayable> enemy = DistinctRandom(g, c.Opponent.HandZone, 3);
				if (own.Count == 0 || enemy.Count == 0)
					return;
				CreateTheotarChoice(g, c, s, own, enemy);
			}));

			// SCH_159 Mindrender Illucia. Original hand cards are held in SETASIDE;
			// copies from the opponent are marked and removed by the end-turn trigger.
			cards["SCH_159"] = Effect(new CustomTask((g, c, s, t, st) => ReplaceWithOpponentCopies(g, c, (IPlayable)s)));
			cards["SCH_159e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) => RestoreIllucia(g, c, s))
				}
			});
			cards["SCH_159e2"] = new CardDef();

			// SCH_305 Secret Passage. Player enchantment survives the spell leaving
			// the hand and restores before the owner's next turn draw.
			cards["SCH_305"] = Effect(new CustomTask((g, c, s, t, st) => OpenSecretPassage(g, c, (IPlayable)s)));
			cards["SCH_305e3"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					RemoveAfterTriggered = true,
					SingleTask = new CustomTask((g, c, s, t, st) => RestoreSecretPassage(c, (Enchantment)s))
				}
			});
			cards["SCH_305d"] = new CardDef();
			cards["SCH_305e"] = new CardDef();
			cards["SCH_305e2"] = new CardDef();


		}

		private static void CreateTheotarChoice(Game g, Controller c, IEntity source,
			IReadOnlyList<IPlayable> own, IReadOnlyList<IPlayable> enemy)
		{
			// The callback is shared by clones: capture immutable IDs, resolve entities in its game.
			int[] enemyIds = enemy.Select(p => p.Id).ToArray();
			Generic.CreateChoiceCards.Invoke(c, source, null, ChoiceType.GENERAL, ChoiceAction.STACK,
				own.Select(p => p.Card).ToArray(), new CustomTask((g2, c2, s2, t2, st2) =>
				{
					if (!(t2 is IPlayable ownOption) || ownOption[GameTag.LINKED_ENTITY] <= 0)
						return;
					c2[TheotarPicked] = ownOption[GameTag.LINKED_ENTITY];
					Generic.CreateChoiceCards.Invoke(c2, s2, null, ChoiceType.GENERAL, ChoiceAction.STACK,
						enemyIds.Select(id => g2.IdEntityDic[id].Card).ToArray(), new CustomTask((g3, c3, s3, t3, st3) =>
						{
							if (!(t3 is IPlayable enemyOption) || enemyOption[GameTag.LINKED_ENTITY] <= 0 || c3[TheotarPicked] <= 0)
								return;
							if (!g3.IdEntityDic.TryGetValue(c3[TheotarPicked], out IPlayable left) ||
								!g3.IdEntityDic.TryGetValue(enemyOption[GameTag.LINKED_ENTITY], out IPlayable right))
								return;
							SwapHandCards(c3, left, right);
							c3.NativeTags.Remove(TheotarPicked);
						}));
					Choice choice = EmeraldDreamMechanics.LastChoice(c2);
					for (int i = 0; i < choice.Choices.Count; i++)
						g2.IdEntityDic[choice.Choices[i]][GameTag.LINKED_ENTITY] = enemyIds[i];
				}));
			Choice first = EmeraldDreamMechanics.LastChoice(c);
			for (int i = 0; i < first.Choices.Count; i++)
				g.IdEntityDic[first.Choices[i]][GameTag.LINKED_ENTITY] = own[i].Id;
		}

		private static void SwapHandCards(Controller c, IPlayable left, IPlayable right)
		{
			if (!(left.Zone is HandZone) || !(right.Zone is HandZone) || left.Controller != c || right.Controller != c.Opponent)
				return;
			int? leftCost = ((Playable)left)._modifiedCost, rightCost = ((Playable)right)._modifiedCost;
			c.HandZone.Remove(left);
			c.Opponent.HandZone.Remove(right);
			((Playable)left)._modifiedCost = leftCost;
			((Playable)right)._modifiedCost = rightCost;
			left.Controller = c.Opponent;
			left[GameTag.CONTROLLER] = c.Opponent.PlayerId;
			right.Controller = c;
			right[GameTag.CONTROLLER] = c.PlayerId;
			Generic.AddHandPhase.Invoke(c, right);
			Generic.AddHandPhase.Invoke(c.Opponent, left);
		}

		private static void ReplaceWithOpponentCopies(Game g, Controller c, IPlayable source)
		{
			foreach (IPlayable card in c.HandZone.ToList())
				MoveToSetaside(c, card, SavedIllucia, source.Id);
			foreach (IPlayable opponentCard in c.Opponent.HandZone.ToList())
			{
				if (c.HandZone.IsFull)
					break;
				IPlayable copy = Generic.Copy(c, source, opponentCard, Zone.HAND);
				copy[TemporaryIllucia] = source.Id;
			}
			Generic.AddEnchantmentBlock(g, Cards.FromId("SCH_159e"), source, c);
		}

		private static void RestoreIllucia(Game g, Controller c, IEntity source)
		{
			var enchantment = (Enchantment)source;
			int frame = enchantment.Creator.Id;
			foreach (IPlayable card in c.HandZone.Where(p => p[TemporaryIllucia] == frame).ToList())
			{
				c.HandZone.Remove(card);
				c.SetasideZone.Add(card);
				card.NativeTags.Remove(TemporaryIllucia);
			}
			foreach (IPlayable card in c.SetasideZone.Where(p => p[SavedIllucia] == frame).ToList())
			{
				card.NativeTags.Remove(SavedIllucia);
				c.SetasideZone.Remove(card);
				Generic.AddHandPhase.Invoke(c, card);
			}
			enchantment.Remove();
		}

		private static void OpenSecretPassage(Game g, Controller c, IPlayable source)
		{
			foreach (IPlayable card in c.HandZone.ToList())
				MoveToSetaside(c, card, SavedPassage, source.Id);
			for (int i = 0; i < 4 && c.DeckZone.Count > 0 && !c.HandZone.IsFull; i++)
			{
				// Replace is a zone move, not a draw: Casts When Drawn and draw counters do not fire.
				IPlayable drawn = c.DeckZone.Draw();
				drawn[TemporaryPassage] = source.Id;
				Generic.AddHandPhase.Invoke(c, drawn);
			}
			Generic.AddEnchantmentBlock(g, Cards.FromId("SCH_305e3"), source, c);
		}

		private static void RestoreSecretPassage(Controller c, Enchantment enchantment)
		{
			int frame = enchantment.Creator.Id;
			foreach (IPlayable card in c.HandZone.Where(p => p[TemporaryPassage] == frame).ToList())
			{
				c.HandZone.Remove(card);
				card.NativeTags.Remove(TemporaryPassage);
				Generic.ShuffleIntoDeck(c, enchantment, card);
			}
			foreach (IPlayable card in c.SetasideZone.Where(p => p[SavedPassage] == frame).ToList())
			{
				card.NativeTags.Remove(SavedPassage);
				c.SetasideZone.Remove(card);
				Generic.AddHandPhase.Invoke(c, card);
			}
			enchantment.Remove();
		}

		internal static void BeforePlay(IPlayable card)
		{
			card.NativeTags.Remove(TemporaryPassage);
			card.NativeTags.Remove(TemporaryIllucia);
		}

	}
}
