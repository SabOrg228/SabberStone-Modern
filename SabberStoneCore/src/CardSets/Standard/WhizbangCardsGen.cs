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

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>Experimental deck recipes and the playable Whizbang cards used by those recipes.</summary>
	internal static class WhizbangCardsGen
	{
		internal sealed class WhizbangDeck
		{
			internal WhizbangDeck(string title, Card token, CardClass heroClass, IReadOnlyList<Card> cards)
			{
				Title = title;
				Token = token;
				HeroClass = heroClass;
				Cards = cards;
			}

			internal string Title { get; }
			internal Card Token { get; }
			internal CardClass HeroClass { get; }
			internal IReadOnlyList<Card> Cards { get; }
		}

		private sealed class CardSpec
		{
			internal CardSpec(string id, int count)
			{
				Id = id;
				Count = count;
			}

			internal string Id { get; }
			internal int Count { get; }
		}

		private sealed class DeckSpec
		{
			internal DeckSpec(string title, CardSpec[] cards, int randomKazakusanTreasureCount = 0)
			{
				Title = title;
				Cards = cards;
				RandomKazakusanTreasureCount = randomKazakusanTreasureCount;
			}

			internal string Title { get; }
			internal CardSpec[] Cards { get; }
			internal int RandomKazakusanTreasureCount { get; }
		}

		private static readonly Dictionary<string, string> TokenByClass = new Dictionary<string, string>
		{
			["Death_Knight"] = "TOY_700t2",
			["Demon_Hunter"] = "TOY_700t9",
			["Druid"] = "TOY_700t7",
			["Hunter"] = "TOY_700t11",
			["Mage"] = "TOY_700t6",
			["Paladin"] = "TOY_700t10",
			["Priest"] = "TOY_700t1",
			["Rogue"] = "TOY_700t3",
			["Shaman"] = "TOY_700t8",
			["Warlock"] = "TOY_700t4",
			["Warrior"] = "TOY_700t12"
		};

		// Kazakusan's native treasure pool. Prefix matching also includes generated
		// tokens and enchantments, which are not playable deck cards.
		private static readonly string[] KazakusanTreasureIds =
		{
			"ONY_005tc5", "ONY_005tc6", "ONY_005ta10", "ONY_005ta3", "ONY_005ta2",
			"ONY_005ta1", "ONY_005ta9", "ONY_005tb7", "ONY_005ta11", "ONY_005ta7",
			"ONY_005ta12", "ONY_005ta13", "ONY_005tb1", "ONY_005ta8", "ONY_005tb14",
			"ONY_005tb13", "ONY_005tb8", "ONY_005tb12", "ONY_005tb9", "ONY_005ta5",
			"ONY_005tb2", "ONY_005ta4", "ONY_005tb5", "ONY_005tb4", "ONY_005tc3",
			"ONY_005ta6", "ONY_005tc1", "ONY_005tc2"
		};

		private static readonly DeckSpec[] Decks =
		{
			new DeckSpec("Death_Knight-0", new[] { new CardSpec("DEEP_003", 2), new CardSpec("GVG_015", 1), new CardSpec("SW_040", 2), new CardSpec("UNG_941", 2), new CardSpec("FIR_939", 2), new CardSpec("LEG_CS3_028", 2), new CardSpec("CS2_013", 2), new CardSpec("CS2_093", 2), new CardSpec("CS2_062", 1), new CardSpec("TOY_504", 1), new CardSpec("TTN_478", 2), new CardSpec("DED_524", 2), new CardSpec("TSC_648", 2), new CardSpec("VAC_305", 2), new CardSpec("TTN_071", 1), new CardSpec("VAC_301", 2), new CardSpec("VAC_700", 2) }),
			new DeckSpec("Demon_Hunter-0", new[] { new CardSpec("TOY_700t9t2", 3), new CardSpec("CORE_YOP_001", 2), new CardSpec("TOY_644", 2), new CardSpec("BT_035", 2), new CardSpec("TOY_028", 2), new CardSpec("BT_921", 2), new CardSpec("TOY_913", 1), new CardSpec("BT_801", 2), new CardSpec("TOY_642", 1), new CardSpec("BT_416", 2), new CardSpec("TOY_641", 2), new CardSpec("TOY_640", 2), new CardSpec("BT_235", 2), new CardSpec("TOY_652", 2), new CardSpec("CS3_020", 2), new CardSpec("TOY_647", 1) }),
			new DeckSpec("Druid-0", new[] { new CardSpec("TOY_700t", 15), new CardSpec("TLC_460", 1), new CardSpec("WON_014", 2), new CardSpec("CS2_013", 2), new CardSpec("BT_130", 2), new CardSpec("EX1_164", 2), new CardSpec("DEEP_028", 1), new CardSpec("REV_365", 1), new CardSpec("TTN_903", 1), new CardSpec("CFM_308", 1), new CardSpec("ICC_085", 1), new CardSpec("DMF_004", 1) }),
			new DeckSpec("Hunter-0", new[] { new CardSpec("VAC_933", 2), new CardSpec("BT_197", 2), new CardSpec("BT_028", 2), new CardSpec("ETC_206", 2), new CardSpec("TIME_609t1", 2), new CardSpec("TIME_609", 2), new CardSpec("TIME_609t2", 2), new CardSpec("WW_364", 2), new CardSpec("TLC_100", 2), new CardSpec("BRM_028", 2), new CardSpec("ETC_836", 2), new CardSpec("RLK_919", 2), new CardSpec("BT_214", 2), new CardSpec("EX1_543", 2), new CardSpec("EDR_471", 2) }),
			new DeckSpec("Mage-0", new[] { new CardSpec("TOY_700t13", 30) }),
			new DeckSpec("Paladin-0", new[] { new CardSpec("ULD_191", 1), new CardSpec("ICC_038", 1), new CardSpec("TSC_908", 1), new CardSpec("BOT_236", 1), new CardSpec("EX1_619", 1), new CardSpec("TRL_307", 1), new CardSpec("CORE_BT_292", 1), new CardSpec("LOOT_088", 1), new CardSpec("ULD_500", 1), new CardSpec("ULD_003", 1), new CardSpec("EX1_382", 1), new CardSpec("LOE_077", 1), new CardSpec("DRG_229", 1), new CardSpec("CS2_093", 1), new CardSpec("WW_815", 1), new CardSpec("CS2_097", 1), new CardSpec("WW_010", 1), new CardSpec("ULD_139", 1), new CardSpec("WW_401", 1), new CardSpec("AV_342", 1), new CardSpec("BRM_001", 1), new CardSpec("DEEP_020", 1), new CardSpec("LOE_011", 1), new CardSpec("ULD_238", 1), new CardSpec("ULD_156", 1), new CardSpec("WW_392", 1), new CardSpec("OG_229", 1), new CardSpec("EX1_383", 1), new CardSpec("DRG_089", 1), new CardSpec("YOD_009", 1) }),
			new DeckSpec("Priest-0", new[] { new CardSpec("TTN_401", 9), new CardSpec("CS3_014", 2), new CardSpec("ETC_449", 2), new CardSpec("CS1_130", 2), new CardSpec("CORE_EX1_193", 1), new CardSpec("TTN_742", 2), new CardSpec("EX1_622", 1), new CardSpec("CS2_234", 2), new CardSpec("LEG_CS3_028", 2), new CardSpec("CS1_112", 2), new CardSpec("ETC_335", 1), new CardSpec("WW_394", 1), new CardSpec("LOOT_516", 1), new CardSpec("GVG_008", 2) }),
			new DeckSpec("Rogue-0", new[] { new CardSpec("EX1_144", 2), new CardSpec("ETC_076", 2), new CardSpec("TOY_510", 2), new CardSpec("TSC_963", 2), new CardSpec("CFM_637", 1), new CardSpec("KAR_069", 2), new CardSpec("TTN_925", 2), new CardSpec("DEEP_014", 2), new CardSpec("DAL_416", 2), new CardSpec("TOY_522", 2), new CardSpec("TOY_521", 2), new CardSpec("TSC_934", 1) }, randomKazakusanTreasureCount: 8),
			new DeckSpec("Shaman-0", new[] { new CardSpec("SCH_427", 2), new CardSpec("CFM_313", 2), new CardSpec("MIS_307", 2), new CardSpec("SW_114", 2), new CardSpec("TOY_700t14", 1), new CardSpec("DAL_433", 2), new CardSpec("BAR_751", 2), new CardSpec("AT_053", 2), new CardSpec("UNG_937", 2), new CardSpec("BAR_040", 2), new CardSpec("CFM_310", 2), new CardSpec("SW_035", 2), new CardSpec("TID_004", 2), new CardSpec("TLC_428", 2), new CardSpec("BAR_041", 1), new CardSpec("REV_018", 1), new CardSpec("BT_100", 2), new CardSpec("TTN_722", 2), new CardSpec("TSC_960", 2), new CardSpec("ULD_173", 1), new CardSpec("TID_005", 2), new CardSpec("DRG_223", 2) }),
			new DeckSpec("Warlock-0", new[] { new CardSpec("WW_092", 2), new CardSpec("TOY_006", 2), new CardSpec("TOY_000", 2), new CardSpec("BAR_916", 1), new CardSpec("WW_441", 2), new CardSpec("WW_042", 2), new CardSpec("BAR_919", 1), new CardSpec("ETC_071", 1), new CardSpec("BAR_917", 2), new CardSpec("DEEP_031", 2), new CardSpec("DAL_554", 1), new CardSpec("DAL_736", 1), new CardSpec("JAM_030", 1) }),
			new DeckSpec("Warrior-0", new[] { new CardSpec("DRG_301", 2), new CardSpec("ULD_160", 2), new CardSpec("DAL_010", 1), new CardSpec("DAL_400", 2), new CardSpec("DAL_413", 2), new CardSpec("ULD_276", 2), new CardSpec("DAL_415", 2), new CardSpec("DRG_020", 2), new CardSpec("ULD_162", 2), new CardSpec("ULD_708", 2), new CardSpec("DAL_729", 1), new CardSpec("ULD_170", 2), new CardSpec("YOD_035", 1), new CardSpec("ULD_168", 1), new CardSpec("DAL_009", 2), new CardSpec("DAL_417", 1), new CardSpec("DAL_422", 1), new CardSpec("BOT_238", 1), new CardSpec("DAL_431", 1) }),
		};

		internal static WhizbangDeck ChooseDeck(Game game)
		{
			// The client has one active recipe per hero class; only the active -0 rows
			// are part of the runtime recipe pool.
			string[] classes = TokenByClass.Keys.ToArray();
			string selectedClass = classes[game.Random.Next(classes.Length)];
			DeckSpec selected = Decks.Single(deck => deck.Title == selectedClass + "-0");
			List<Card> cards = Expand(selected, game);
			return new WhizbangDeck(selected.Title, Cards.FromId(TokenByClass[selectedClass]),
				HeroClassOf(selectedClass), cards);
		}

		private static CardClass HeroClassOf(string name)
		{
			return (CardClass)Enum.Parse(typeof(CardClass), name.Replace("_", string.Empty), ignoreCase: true);
		}

		private static List<Card> Expand(DeckSpec deck, Game game)
		{
			var cards = new List<Card>();
			if (deck.RandomKazakusanTreasureCount > 0)
			{
				Card[] pool = KazakusanTreasureIds.Select(Cards.FromId).ToArray();
				for (int i = 0; i < deck.RandomKazakusanTreasureCount; i++)
					cards.Add(pool[game.Random.Next(pool.Length)]);
			}

			foreach (CardSpec spec in deck.Cards)
			{
				Card card = Cards.FromId(spec.Id);
				for (int i = 0; i < spec.Count; i++)
					cards.Add(card);
			}
			return cards;
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// DeckRules.Apply is the public pre-mulligan hook for this card. The loader
			// registers the card itself; no duplicate Start-of-Game trigger is needed.
			cards[DeckRules.Whizbang] = new CardDef();
			cards["TOY_700h"] = new CardDef();
			// Deck-description tokens are removed by DeckRules after the recipe is
			// selected. They are not playable cards and must not receive a guessed
			// power (the Warrior Lackey aura belongs only to TOY_700t12).
			foreach (string id in TokenByClass.Values)
				cards[id] = new CardDef();
			cards["TOY_700t12e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.SetCost(0))
				{
					Condition = new SelfCondition(p => p.Card[GameTag.MARK_OF_EVIL] == 1)
				}
			});

			cards["TOY_700t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					Card[] pool = Cards.FormatTypeCards(game.FormatType)
						.Where(card => Cards.CanGenerate(card) && card.Cost <= controller.RemainingMana &&
							Cards.IsClassOrNeutral(card, CardClass.DRUID) &&
							(card.Type == CardType.MINION ||
							 (card.Type == CardType.SPELL && Cards.IsClassCard(card, CardClass.DRUID))))
						.ToArray();
					if (pool.Length == 0)
						return;
					Card[] offers = DiscoverTask.GetChoices(new[] { pool }, 3, game.Random);
					Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL,
						ChoiceAction.HAND, offers, null);
				})
			});
			cards["TOY_700t13"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerActivation = TriggerActivation.HAND,
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						MorphInHand(game, controller, source as IPlayable, target);
					})
				}
			});
			cards["TOY_700t13e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
						MorphInHand(game, controller, null, target))
				}
			});
			cards["TOY_700t14"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
					BeginQuestingDeck(game, controller, (IPlayable)source))
			});
			cards["TOY_700t9t2"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					Card[] offers = CraftHandCardsGen.SelectZephrysCards(game, controller);
					Generic.CreateChoiceCards.Invoke(controller, source, null, ChoiceType.GENERAL,
						ChoiceAction.HAND, offers, null);
				})
			});

			cards["TOY_504"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					DrawSlimes(game, controller);
				})
			});
			cards["TOY_504t"] = new CardDef();
			cards["TOY_641"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((game, controller, source, target, stack) =>
				{
					IPlayable demon = DrawMatching(game, controller, p => p.Card.IsRace(Race.DEMON));
					if (demon?.Zone == controller.HandZone)
						Effects.ReduceCost(2).ApplyTo(demon);
				})
			});
			cards["AV_342"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					SummonDefender(game, controller, source);
					if (controller.AmountHeroHealedThisTurn > 0)
						SummonDefender(game, controller, source);
				})
			});
			cards["BAR_040"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_IF_AVAILABLE, 0 } }, new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (!controller.BoardZone.Any(p => p.Card.IsRace(Race.MURLOC) && p != source))
						return;
					if (target is ICharacter chosen)
						Generic.DamageCharFunc.Invoke((IPlayable)source, chosen, 2, false);
				})
			})
			{
				TargetingAvailability = (controller, card) => controller.BoardZone.Any(minion => minion.Card.IsRace(Race.MURLOC))
			};
			cards["BAR_041"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					foreach (Minion minion in controller.BoardZone)
					{
						Effects.Attack_N(1).ApplyTo(minion);
						Effects.Health_N(1).ApplyTo(minion);
						if (minion.Card.IsRace(Race.MURLOC))
						{
							Effects.Attack_N(1).ApplyTo(minion);
							Effects.Health_N(1).ApplyTo(minion);
						}
					}
				})
			});
			cards["BT_416"] = DemonDiscount("BT_416e");
			cards["CORE_BT_416"] = DemonDiscount("BT_416e");
			cards["BT_416e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
				{
					Condition = SelfCondition.IsRace(Race.DEMON),
					RemoveTrigger = (TriggerType.PLAY_MINION, SelfCondition.IsRace(Race.DEMON))
				}
			});
			cards["ETC_449"] = new CardDef(new Power { PowerTask = new HealTask(3, EntityType.FRIENDS) });
			cards["WW_394"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					foreach (IPlayable card in controller.HandZone.Where(p => p != source && p.Cost == 1).ToArray())
						if (!controller.HandZone.IsFull)
							Generic.Copy(controller, source, card, Zone.HAND);
				})
			});
			cards["YOD_009"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					foreach (Minion minion in controller.BoardZone.Concat(controller.Opponent.BoardZone).ToArray())
					{
						minion.Controller.BoardZone.Remove(minion);
						minion[GameTag.ZONE] = (int)Zone.REMOVEDFROMGAME;
					}
				})
			});
			cards["YOD_009h"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						new CastRandomSpellTask().Process(game, controller, source, null, stack);
					})
				}
			});
			cards["YOD_035"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p.Card[GameTag.MARK_OF_EVIL] == 1),
					SingleTask = new AddLackeyTask(1)
				}
			});
			cards["TID_004"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					Generic.AddEnchantmentBlock(game, Cards.FromId("TID_004e"), (IPlayable)source, controller, 2);
				})
			});
			cards["TID_004e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2))
				{
					Condition = new SelfCondition(p => p.Card.IsRace(Race.MURLOC))
				},
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					OwnerCondition = (owner, played) =>
						owner is not Enchantment enchantment || enchantment.Creator?.Id != played.Id,
					Condition = new SelfCondition(p => p.Card.IsRace(Race.MURLOC)),
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						if (source is not Enchantment enchantment)
							return;
						enchantment[GameTag.TAG_SCRIPT_DATA_NUM_1]--;
						if (enchantment[GameTag.TAG_SCRIPT_DATA_NUM_1] <= 0)
							enchantment.Remove();
					})
				}
			});
			cards["BAR_919"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, controller, source, target, stack) =>
				{
					if (controller.DeckZone.Count == 0 && !controller.BoardZone.IsFull)
						new SummonTask("BAR_919t").Process(game, controller, source, target, stack);
				})
			});
			cards["BAR_919t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new CustomTask((game, controller, source, target, stack) =>
					{
						while (!controller.BoardZone.IsFull)
							new SummonTask("BAR_914t3").Process(game, controller, source, target, stack);
					})
				}
			});
			cards["BAR_914t3"] = new CardDef();
			cards["BT_100"] = new CardDef(new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 } }, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(3, EntityType.TARGET, true),
					new RandomMinionTask(GameTag.COST, 3), new SummonTask())
			});
		}

		private static CardDef DemonDiscount(string enchantment) => new CardDef(new Power
		{
			PowerTask = new AddEnchantmentTask(enchantment, EntityType.CONTROLLER)
		});

		private static IPlayable DrawMatching(Game game, Controller controller, Func<IPlayable, bool> filter)
		{
			IPlayable[] candidates = controller.DeckZone.Where(filter).ToArray();
			if (candidates.Length == 0)
				return null;
			IPlayable picked = candidates[game.Random.Next(candidates.Length)];
			return Generic.DrawBlock(controller, picked);
		}

		private static void MorphInHand(Game game, Controller controller, IPlayable source, IPlayable target)
		{
			IPlayable card = source ?? target;
			if (card == null || card.Zone != controller.HandZone)
				return;

			Card[] pool = Cards.FormatTypeCards(game.FormatType)
				.Where(candidate => candidate.Collectible && Cards.CanGenerate(candidate) &&
					Cards.IsClassOrNeutral(candidate, CardClass.MAGE) &&
					candidate.Type != CardType.HERO && candidate.Type != CardType.HERO_POWER &&
					!candidate.IsQuest && candidate.Cost <= controller.RemainingMana)
				.ToArray();
			if (pool.Length == 0)
				return;

			IPlayable transformed = Generic.ChangeEntityBlock.Invoke(controller, card,
				pool[game.Random.Next(pool.Length)], true);
			if (transformed == null)
				return;

			Effects.ReduceCost(1).ApplyTo(transformed);
			// ChangeEntityBlock removes the hand trigger. Reattach the persistent
			// enchantment after every transformation so the card morphs again next turn.
			Generic.AddEnchantmentBlock(game, Cards.FromId("TOY_700t13e"), transformed, transformed);
		}

		private static void BeginQuestingDeck(Game game, Controller controller, IPlayable source)
		{
			// This special effect starts the original three Shaman quests. Unlike a
			// quest played from hand, it may add distinct quests beyond the ordinary
			// primary quest slot after the shared quest-zone update.
			foreach (string id in new[] { "SW_031", "ULD_291", "UNG_942" })
			{
				Spell quest = Entity.FromCard(controller, Cards.FromId(id)) as Spell;
				if (quest == null || controller.SecretZone.IsFull)
					break;
				if (controller.SecretZone.Quest?.Card.Id == id || controller.SecretZone.Any(card => card.Card.Id == id))
					continue;
				quest.Power?.Trigger?.Activate(quest);
				controller.SecretZone.Add(quest);
				quest.IsExhausted = true;
			}

			DrawMatching(game, controller, p => p.Card.IsRace(Race.MURLOC));
			DrawMatching(game, controller, p => p.Card.HasOverload);
		}

		private static void DrawSlimes(Game game, Controller controller)
		{
			for (int i = 0; i < 2; i++)
			{
				IPlayable drawn = DrawMatching(game, controller, p => p.Card.Type == CardType.SPELL && p.Cost >= 5);
				// Draw triggers can transform a spell into a different card type.
				if (!(drawn is Spell) || drawn.Zone != controller.HandZone)
					continue;
				Card spell = drawn.Card;
				Card template = Cards.FromId("TOY_504t");
				var tags = new Dictionary<GameTag, int>(template.Tags)
				{
					[GameTag.COST] = drawn.Cost,
					[GameTag.ATK] = drawn.Cost,
					[GameTag.HEALTH] = drawn.Cost
				};
				var requirements = spell.PlayRequirements.Where(pair => pair.Key.ToString().Contains("TARGET"))
					.ToDictionary(pair => pair.Key, pair => pair.Value);
				requirements.Remove(PlayReq.REQ_TARGET_TO_PLAY);
				requirements.Remove(PlayReq.REQ_TARGET_FOR_COMBO);
				if (spell.TargetingType != TargetingType.None) requirements[PlayReq.REQ_TARGET_IF_AVAILABLE] = 0;
				// The spell's cost becomes the Slime's printed stats, including after a bounce or copy.
				var slime = new Card(template.Id + "/" + spell.Id + "/" + drawn.Cost, template.AssetId,
					tags.Select(pair => new Tag(pair.Key, pair.Value)).Concat(new[]
					{
						new Tag(GameTag.CARDNAME, template.Name),
						new Tag(GameTag.CARDTEXT, "Battlecry: Cast " + spell.Name + ".")
					}).ToArray(), requirements, Array.Empty<string>(), Array.Empty<Tag>())
				{
					Power = new Power
					{
						InfoCardId = template.Id,
						TargetingCondition = spell.Power?.TargetingCondition,
						PowerTask = new CustomTask((g, c, s, t, st) =>
						{
							ICharacter destination = spell.TargetingType == TargetingType.None ? null : t as ICharacter;
							if (spell.TargetingType != TargetingType.None && destination == null) return;
							var cast = (Spell)Entity.FromCard(c, spell);
							if (spell.ChooseOne) cast[GameTag.CHOOSE_BOTH] = 1;
							Generic.CastSpell(c, g, cast, destination, 0);
						})
					},
					Implemented = true
				};
				IPlayable transformed = Generic.ChangeEntityBlock.Invoke(controller, drawn, slime, true);
				if (transformed != null)
					transformed[GameTag.TAG_SCRIPT_DATA_NUM_1] = spell.AssetId;
			}
		}

		private static void SummonDefender(Game game, Controller controller, IEntity source)
		{
			if (controller.BoardZone.IsFull)
				return;
			IPlayable defender = Entity.FromCard(controller, Cards.FromId("AV_342t"));
			Generic.SummonBlock.Invoke(game, (Minion)defender, -1, source);
		}
	}
}
