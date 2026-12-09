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
using M64G = SabberStoneCore.CardSets.Standard.DarkGiftCardsGen;
using M66 = SabberStoneCore.CardSets.Standard.RewindCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class LaughingSisterCardsGen
	{
        private sealed class ReturnedMinionCost : IAura
        {
            public IPlayable Owner { get; private set; }
            private static readonly IEffect Cost = Effects.SetCost(1);
            private IPlayable Target => (IPlayable)((Enchantment)Owner).Target;
            public void Activate(IPlayable owner)
            {
                var aura=new ReturnedMinionCost { Owner=owner };
                owner.OngoingEffect=aura;owner.Game.Auras.Add(aura);
                Cost.ApplyAuraTo(aura.Target);
            }
            public void Clone(IPlayable clone)
            {
                var aura=new ReturnedMinionCost { Owner=clone };
                clone.OngoingEffect=aura;clone.Game.Auras.Add(aura);
            }
            public void Update() { if(Target.Zone != Target.Controller.HandZone) Remove(); }
            public void Remove()
            {
                Cost.RemoveAuraFrom(Target);Owner.Game.Auras.Remove(this);
                if(Owner.OngoingEffect==this) Owner.OngoingEffect=null;
            }
        }
		private static readonly string[] Dreams =
		{
			"DREAM_01", "DREAM_02", "DREAM_03", "DREAM_04", "DREAM_05"
		};

		private static readonly SelfCondition RushMinion =
			new SelfCondition(entity => entity is Minion minion && !(entity is Location) && minion.IsRush);

		private static readonly Dictionary<PlayReq, int> FriendlyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 },
			{ PlayReq.REQ_FRIENDLY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> ElementalTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_IF_AVAILABE_AND_ELEMENTAL_PLAYED_LAST_TURN, 0 },
			{ PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> AnyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 },
			{ PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static Minion SummonMinion(Game g, Controller c, IEntity source, Card card)
		{
			if (card == null || c.BoardZone.IsFull)
				return null;
			Minion minion = (Minion)Entity.FromCard(c, card);
			Generic.SummonBlock.Invoke(g, minion, -1, source);
			return minion;
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// Ysera the Dreamer: add one copy of each Dream card.
			cards["LEG_CS3_033"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (string dream in Dreams)
						M64.AddCopy(c, s, Cards.FromId(dream));
				})
			});

			// Clumsy Steward: every card drawn by either player becomes Temporary.
			cards["WORK_040"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DRAW)
				{
					TriggerSource = TriggerSource.ALL,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (t is IPlayable drawn && drawn.Zone is HandZone)
							M64.MakeTemporary(g, s, drawn);
					})
				}
			});

			// Arator the Redeemer: double the current stats of friendly Silver Hand Recruits and give Taunt.
			cards["MEND_804"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is IPlayable source))
						return;
					foreach (Minion recruit in c.BoardZone
						.Where(minion => minion.Card.Id == "CS2_101t")
						.ToList())
						Generic.AddEnchantmentBlock(g, Cards.FromId("MEND_804e"), source, recruit);
				})
			});
			cards["MEND_804e"] = new CardDef(new Power
			{
				Enchant = new Enchant(
					ATK.Effect(EffectOperator.MUL, 2),
					Health.Effect(EffectOperator.MUL, 2),
					Effects.TauntEff)
			});

			// Twisted Pack: five random non-neutral cards from classes other than the owner's class.
			cards["MIS_708"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 5 && !c.HandZone.IsFull; i++)
					{
						Card card = M63.RandomCard(g, p =>
							p.Class != CardClass.NEUTRAL && !Cards.IsClassOrNeutral(p, c.HeroClass));
						if (card == null)
							break;
						M64.AddTemporary(g, c, s, card);
					}
				})
			});

			// Athletic Studies: Discover a Rush minion, then discount the next Rush minion in hand.
			cards["SCH_237"] = new CardDef(new Power
			{
				PowerTask = ComplexTask.Create(
					M63.Discover(card => card.Type == CardType.MINION && card[GameTag.RUSH] > 0),
					new AddEnchantmentTask("SCH_237e", EntityType.CONTROLLER))
			});
			cards["SCH_237e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.HAND, Effects.ReduceCost(1))
				{
					Condition = RushMinion,
				},
                Trigger = new Trigger(TriggerType.PLAY_MINION)
                {
                    TriggerSource=TriggerSource.FRIENDLY,
                    Condition=RushMinion,
                    SingleTask=RemoveEnchantmentTask.Task
                }
			});

			// Soul Seeker: exchange this minion with a random minion in the opponent's deck.
			cards["MAW_004"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is Minion seeker) || seeker.Zone != c.BoardZone)
						return;
					IPlayable[] candidates = c.Opponent.DeckZone
						.Where(card => card is Minion && !(card is Location))
						.ToArray();
					if (candidates.Length == 0)
						return;

					g.OnRandomHappened(true);
					IPlayable taken = c.Opponent.DeckZone.Remove(candidates[g.Random.Next(candidates.Length)]);
					if (!(taken is Minion summoned))
						return;

					c.BoardZone.Remove(seeker);
					seeker.Controller = c.Opponent;
					seeker[GameTag.CONTROLLER] = c.Opponent.PlayerId;
					Generic.ShuffleIntoDeck(c.Opponent, seeker, seeker);

					summoned.Controller = c;
					summoned[GameTag.CONTROLLER] = c.PlayerId;
					Generic.SummonBlock(g, summoned, -1, seeker);
				})
			});

			// Bibliomite: choose a card in hand and shuffle that concrete entity into its deck.
			cards["REV_511"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					HandAndPlayMechanics.ChooseInHand(c, s, c.HandZone, (g2, c2, s2, card) =>
						HandAndPlayMechanics.ShuffleFromHand(c2, s2, card)))
			});

			// Chamber of Aspects: activation opens a hand-card choice and buffs the chosen minion.
			// The activation itself has no board target; the hand choice is resolved by the power.
			LocationMechanics.Untargeted("CATA_477");
			cards["CATA_477"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
					HandAndPlayMechanics.ChooseInHand(c, s,
						c.HandZone.Where(card => card is Minion && !(card is Location)),
						(g2, c2, s2, card) =>
							Generic.AddEnchantmentBlock(g2, Cards.FromId("CATA_477e"), (IPlayable)s2, card)))
			});
			cards["CATA_477e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(2))
			});

			// Hero's Welcome: Discover a Legendary minion to summon and set its stats to 10/10.
			cards["DINO_424"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c,
						card => card.Type == CardType.MINION && card.Rarity == Rarity.LEGENDARY);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.SUMMON, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 is Minion summoned)
								Effects.SetAttackHealth(10).ToList().ForEach(effect => effect.ApplyTo(summoned));
						}));
				})
			});
			cards["DINO_424e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(10)) });

			// Charity: copy the friendly minions recorded as dead this turn and give each +3/+3.
			cards["MEND_805"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int remaining = c.NumFriendlyMinionsThatDiedThisTurn;
					ReadOnlySpan<IPlayable> graveyard = c.GraveyardZone.GetSpan();
					for (int i = graveyard.Length - 1; i >= 0 && remaining > 0 && !c.HandZone.IsFull; i--)
					{
						IPlayable dead = graveyard[i];
						if (!dead.ToBeDestroyed || dead.Card.Type != CardType.MINION)
							continue;
						remaining--;
						IPlayable copy = M64.AddCopy(c, s, dead.Card);
						if (copy != null)
							Generic.AddEnchantmentBlock(g, Cards.FromId("MEND_805e"), (IPlayable)s, copy);
					}
				})
			});
			cards["MEND_805e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) });

			// Hulking Overfiend: a successful kill grants one additional attack this turn.
			cards["BT_487"] = new CardDef(new Power
			{
				Trigger = TriggerBuilder.Type(TriggerType.AFTER_ATTACK)
					.SetTask(new SetGameTagTask(GameTag.EXHAUSTED, 0, EntityType.SOURCE))
					.SetCondition(SelfCondition.IsDefenderDead)
					.SetSource(TriggerSource.SELF)
					.GetTrigger()
			});

			// Firegill: Kindred gives Rush to every other friendly minion.
			cards["DINO_404"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(s is IPlayable source))
						return;
					int count = M64.KindredCount(c, source.Card);
					for (int repeat = 0; repeat < count; repeat++)
						foreach (Minion minion in c.BoardZone.Where(m => m != s && !(m is Location)).ToList())
							Effects.Rush.ApplyTo(minion);
				})
			});

			// Spontaneous Combustion: target selection is available only after an Elemental was played last turn.
			cards["GDB_456"] = new CardDef(ElementalTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.NumElementalsPlayedLastTurn > 0 && t is ICharacter chosen)
					{
						Generic.DamageCharFunc.Invoke((IPlayable)s, chosen, 4, true);
						return;
					}
					List<ICharacter> enemies = c.Opponent.BoardZone.Cast<ICharacter>().ToList();
					enemies.Add(c.Opponent.Hero);
					if (enemies.Count == 0)
						return;
					g.OnRandomHappened(true);
					Generic.DamageCharFunc.Invoke((IPlayable)s, enemies[g.Random.Next(enemies.Count)], 4, true);
				})
			});

			// Disciple of Demise: destroy one other minion, plus one for every Dragon held.
			cards["TIME_EVENT_301"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int repeats = 1 + c.HandZone.Count(card => card.Card.IsRace(Race.DRAGON));
					for (int i = 0; i < repeats; i++)
					{
						List<Minion> candidates = c.BoardZone.Concat(c.Opponent.BoardZone)
							.Where(minion => minion != s && !minion.ToBeDestroyed && !(minion is Location)).ToList();
						if (candidates.Count == 0)
							break;
						g.OnRandomHappened(true);
						Minion victim = candidates[g.Random.Next(candidates.Count)];
						victim.Destroy();
						g.DeathProcessingAndAuraUpdate();
					}
				})
			});

			// Window Shopper: Miniaturize is handled by the shared play hook; the Battlecry discovers a Demon.
			cards["TOY_652"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c, card => card.Type == CardType.MINION && card.IsRace(Race.DEMON));
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 is Minion demon && s2 is Minion shopper)
							{
								Generic.AddEnchantmentBlock(g2, Cards.FromId("TOY_652e"), shopper, demon, shopper.AttackDamage, shopper.Health);
								Generic.AddEnchantmentBlock(g2, Cards.FromId("TOY_652e2"), shopper, demon, shopper.Cost);
							}
						}));
				})
			});
			cards["TOY_652e"] = new CardDef(new Power { Enchant = new Enchant(ATK.Effect(EffectOperator.SET, 0), Health.Effect(EffectOperator.SET, 0)) { UseScriptTag = true } });
			cards["TOY_652e2"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true } });
			cards["TOY_652t"] = cards["TOY_652"];

			// Serpentbloom: give a friendly Beast Poisonous.
			cards["WC_007"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 },
				{ PlayReq.REQ_FRIENDLY_TARGET, 0 }, { PlayReq.REQ_TARGET_WITH_RACE, (int)Race.BEAST }
			}, new Power { PowerTask = new AddEnchantmentTask("WC_007e", EntityType.TARGET) });
			cards["WC_007e"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.POISONOUS, EffectOperator.SET, 1))
			});

			// Doggie Biscuit: +2/+3 on play; after this card is traded give a random friendly minion Rush.
			cards["DED_009"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
			}, new Power
			{
				PowerTask = new AddEnchantmentTask("DED_009e", EntityType.TARGET),
				Trigger = new Trigger(TriggerType.TRADE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						List<Minion> friendly = c.BoardZone.Where(m => !(m is Location) && !m.ToBeDestroyed).ToList();
						if (friendly.Count == 0)
							return;
						g.OnRandomHappened(true);
						Effects.Rush.ApplyTo(friendly[g.Random.Next(friendly.Count)]);
					})
				}
			});
			cards["DED_009e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(3)) });

			// Worgen Roadie gives the opponent an Instrument Case; the token adds a random weapon when destroyed.
			cards["ETC_098"] = new CardDef(new Power { PowerTask = new SummonOpTask("ETC_098t") });
			cards["ETC_098t"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					Card weapon = M63.RandomCard(g, card => card.Type == CardType.WEAPON);
					if (weapon != null)
						M66.AddToHand(c.Opponent, s, weapon);
				})
			});

			// Stranglethorn Heart: resurrect every friendly Beast that died and cost at least five.
			cards["ETC_208"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable[] dead = c.GraveyardZone.GetAll()
						.Where(p => p is Minion && p.Card.IsRace(Race.BEAST) && p.Card.Cost >= 5 && p.ToBeDestroyed)
						.ToArray();
					foreach (IPlayable corpse in dead)
					{
						if (c.BoardZone.IsFull)
							break;
						Minion resurrected = Entity.FromCard(c, corpse.Card) as Minion;
						if (resurrected != null)
							Generic.SummonBlock.Invoke(g, resurrected, -1, s);
					}
				})
			});

			// Unpopular Has-Been: summon a random five-cost minion from the Wild-only past pool.
			cards["ETC_349"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Card> pool = M64G.PastPool()
						.Where(card => card.Type == CardType.MINION && card.Cost == 5 && Cards.CanGenerate(card))
						.ToList();
					Card choice = M74.RandomOf(g, pool);
					if (choice != null)
						M63.Summon(g, c, s, choice);
				})
			});

			// Pozzik, Audio Engineer: give the opponent two Audio Bots and summon those entities on death.
			cards["ETC_425"] = new CardDef(new Power
			{
				PowerTask = new AddCardTo("ETC_425t", EntityType.OP_HAND, 2),
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable bot in c.Opponent.HandZone
						.Where(card => card.Card.Id == "ETC_425t" && card[GameTag.DISPLAYED_CREATOR] == s.Id)
						.Take(2)
						.ToList())
					{
						if (c.BoardZone.IsFull)
							break;
						c.Opponent.HandZone.Remove(bot);
						bot.Controller = c;
						bot[GameTag.CONTROLLER] = c.PlayerId;
						Generic.SummonBlock.Invoke(g, (Minion)bot, -1, s);
					}
				})
			});
			cards["ETC_425t"] = new CardDef();

			// Record Scratcher: combo cards played while equipped increase the mana refresh on death.
			const GameTag RecordScratcherCombo = (GameTag)90937;
			cards["ETC_518"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					TriggerActivation = TriggerActivation.PLAY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (s is Weapon && t is IPlayable played && played.Card.Combo)
							s[RecordScratcherCombo] = s[RecordScratcherCombo] + 1;
					})
				},
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					int amount = 1 + s[RecordScratcherCombo];
					c.UsedMana = Math.Max(0, c.UsedMana - amount);
				})
			});

			// Deathbringer Saurfang: only the returned entity changes its payment to Health.
			cards["LEG_RLK_082"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					new ReturnHandTask(EntityType.SOURCE).Process(g, c, s, t, st);
					if (s is IPlayable returned && returned.Zone is HandZone)
						returned[GameTag.CARD_COSTS_HEALTH] = 1;
				})
			});

			// Survival of the Fittest: +4/+4 to all friendly minions in hand, deck, and battlefield.
			cards["SCH_609"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (IPlayable minion in c.HandZone.Concat(c.DeckZone).Concat(c.BoardZone)
						.Where(card => card.Card.Type == CardType.MINION)
						.ToList())
						M74.Enchant(g, s, minion, "SCH_609e");
				})
			});
			cards["SCH_609e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(4)) });

			// Call of the Grave: Discover a Deathrattle minion and trigger it when playable with current mana.
			cards["SW_440"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] offers = M64.DiscoverChoices(g, c,
						card => card.Type == CardType.MINION && card.Deathrattle);
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers,
						new CustomTask((g2, c2, s2, t2, st2) =>
						{
							if (t2 is IPlayable picked && picked.Zone is HandZone && picked.Cost <= c2.RemainingMana)
								picked.ActivateTask(PowerActivation.DEATHRATTLE);
						}));
				})
			});

			// PMM Infinitizer: set a friendly minion to 8/8 and suppress hero attacks for this turn.
			cards["TIME_043"] = new CardDef(FriendlyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target))
						return;
					Generic.AddEnchantmentBlock(g, Cards.FromId("TIME_043e"), (IPlayable)s, target);
					Generic.AddEnchantmentBlock(g, Cards.FromId("TIME_043e2"), (IPlayable)s, target);
				})
			});
			cards["TIME_043e"] = new CardDef(new Power { Enchant = new Enchant(Effects.SetAttackHealth(8)) });
			cards["TIME_043e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(new Effect(GameTag.CANNOT_ATTACK_HEROES, EffectOperator.SET, 1)),
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					SingleTask = new SetGameTagTask(GameTag.CANNOT_ATTACK_HEROES, 0, EntityType.TARGET),
					RemoveAfterTriggered = true
				}
			});

			// Divine Augur: every minion in hand becomes a square with its higher current stat.
			cards["TIME_429"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion minion in c.HandZone.OfType<Minion>().ToList())
					{
						int stat = Math.Max(minion.AttackDamage, minion.Health);
						Effects.SetAttack(stat).ApplyTo(minion);
						Effects.SetMaxHealth(stat).ApplyTo(minion);
					}
				})
			});

			// Past Gnomeregan advances through its three location forms after each activation.
			LocationMechanics.Targets("TIME_044",
				(location, target) => LocationMechanics.IsFriendlyMinion(location, target));
			LocationMechanics.Targets("TIME_044t1",
				(location, target) => LocationMechanics.IsFriendlyMinion(location, target));
			LocationMechanics.Targets("TIME_044t2",
				(location, target) => LocationMechanics.IsFriendlyMinion(location, target));
			cards["TIME_044"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion minion)
						Generic.AddEnchantmentBlock(g, Cards.FromId("TIME_044e"), (IPlayable)s, minion);
					Generic.ChangeEntityBlock(c, (IPlayable)s, Cards.FromId("TIME_044t1"), false);
				})
			});
			cards["TIME_044t1"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion minion)
					{
						Generic.AddEnchantmentBlock(g, Cards.FromId("TIME_044e"), (IPlayable)s, minion);
						Generic.AddEnchantmentBlock(g, Cards.FromId("TIME_044t1e"), (IPlayable)s, minion);
					}
					Generic.ChangeEntityBlock(c, (IPlayable)s, Cards.FromId("TIME_044t2"), false);
				})
			});
		cards["TIME_044t2"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion minion))
						return;
					Generic.AddEnchantmentBlock(g, Cards.FromId("TIME_044e"), (IPlayable)s, minion);
					Generic.AddEnchantmentBlock(g, Cards.FromId("TIME_044t1e"), (IPlayable)s, minion);
					minion.HasDivineShield = true;
				})
			});
			cards["TIME_044e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(2), Effects.Health_N(1)) });
			cards["TIME_044t1e"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					SingleTask = new DamageTask(2, EntityType.OP_HERO)
				}
			});

			// Wildpaw Gnoll discounts itself for non-Rogue class cards that entered this hand.
			cards["AV_298"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p =>
				{
					return p.Controller[(GameTag)90932];
				})
			});

			// Solitude discovers two minions, then discounts only minions held after both choices.
            cards["TIME_448"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g,c,s,t,st) =>
                {
                    Card[] offers=M64.DiscoverChoices(g,c,card=>card.Type==CardType.MINION);
                    if(offers.Length==0) return;
                    Generic.CreateChoiceCards(c,s,null,ChoiceType.GENERAL,ChoiceAction.HAND,offers,
                        new CustomTask((g2,c2,s2,t2,st2)=>
                        {
                            Card[] second=M64.DiscoverChoices(g2,c2,card=>card.Type==CardType.MINION);
                            if(second.Length==0) return;
                            Generic.CreateChoiceCards(c2,s2,null,ChoiceType.GENERAL,ChoiceAction.HAND,second,
                                new CustomTask((g3,c3,s3,t3,st3)=>
                                {
                                    if(!c3.DeckZone.Any(p=>p.Card.Type==CardType.MINION))
                                        foreach(var minion in c3.HandZone.Where(p=>p.Card.Type==CardType.MINION).ToArray())
                                            Effects.ReduceCost(2).ApplyTo(minion);
                                }));
                        }));
                })
            });

            // Power.log: all four Attack/Health values are redistributed across the two summoned minions.
            cards["TIME_859"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g,c,s,t,st)=>
                {
                    var summoned=new List<Minion>();
                    foreach(int cost in new[]{10,1})
                    {
                        Card selected=M63.RandomCard(g,p=>p.Type==CardType.MINION && p.Cost==cost);
                        Minion minion=SummonMinion(g,c,s,selected);
                        if(minion!=null) summoned.Add(minion);
                    }
                    var values=summoned.SelectMany(p=>new[]{p.AttackDamage,p.Health}).ToList();
                    for(int i=values.Count-1;i>0;i--) {int j=g.Random.Next(i+1);int value=values[i];values[i]=values[j];values[j]=value;}
                    if(values.Count>1) g.OnRandomHappened(true);
                    for(int i=0;i<summoned.Count;i++)
                    {
                        Effects.SetAttack(values[2*i]).ApplyTo(summoned[i]);
                        Effects.SetMaxHealth(values[2*i+1]).ApplyTo(summoned[i]);
                        summoned[i].Damage=0;
                    }
                })
            });

            // Dark Iron Harbinger summons the existing Doomsayer implementation.
			cards["TIME_EVENT_300"] = new CardDef(new Power
			{
				DeathrattleTask = new SummonTask("CORE_NEW1_021")
			});

			// Eternal Bloodpetal leaves a seedling that grows back into the Bloodpetal.
			cards["TLC_234"] = new CardDef(new Power { DeathrattleTask = new SummonTask("TLC_234t") });
			cards["TLC_234t"] = new CardDef(new Power { DeathrattleTask = new SummonTask("TLC_234") });

			// The keyword-wide repeat mechanism must cover every Kindred card before this battlecry is enabled.
/*// The next Kindred effect is marked on the controller and consumed by the two Kindred spells below.
			cards["TLC_251"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => c[NextKindredTwice] = 1)
			});
			*/
			cards["TLC_447"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (t is Minion victim)
						victim.Destroy();
					int repeats = M64.KindredCount(c, Cards.FromId("TLC_447"));
					for (int i = 0; i < repeats; i++)
						foreach (Minion minion in c.BoardZone.Concat(c.Opponent.BoardZone).ToList())
							Generic.DamageCharFunc.Invoke((IPlayable)s, minion, 2, false);
				})
			});

			// Ravenous Devilsaur destroys a minion and, with Kindred, gains its current stats.
			cards["TLC_829"] = new CardDef(AnyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion victim))
						return;
					int attack = victim.AttackDamage;
					int health = victim.Health;
					victim.Destroy();
					int count = M64.KindredCount(c, Cards.FromId("TLC_829"));
					for (int i = 0; i < count; i++)
					{
						Effects.Attack_N(attack).ApplyTo((Minion)s);
						Effects.Health_N(health).ApplyTo((Minion)s);
					}
				})
			});

			// Pterrordax Egg summons a 3/3 and drains one Health from every other minion.
			cards["TLC_831"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					Minion pterrordax = c.BoardZone.IsFull ? null : Entity.FromCard(c, Cards.FromId("TLC_831t")) as Minion;
                    if (pterrordax != null) Generic.SummonBlock(g, pterrordax, -1, s);
					if (pterrordax == null)
						return;
					foreach (Minion minion in c.BoardZone.Concat(c.Opponent.BoardZone)
						.Where(minion => minion != pterrordax && !minion.Untouchable && !minion.ToBeDestroyed).ToList())
					{
						Effects.Health_N(-1).ApplyTo(minion);
						Effects.Health_N(1).ApplyTo(pterrordax);
					}
				})
			});

			// Questing Assistant checks whether a quest was played before dealing its battlecry damage.
			cards["TLC_987"] = new CardDef(new Dictionary<PlayReq, int>
			{
				{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
			}, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.PlayHistory.Any(entry => entry.SourceCard.IsQuest) && t is ICharacter target)
						Generic.DamageCharFunc.Invoke((IPlayable)s, target, 3, true);
				})
			});

			// Stormcoil Mothership summons two random low-cost Mechs from the native format pool.
			cards["TSC_645"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					List<Card> pool = M63.FormatPool(g)
						.Where(card => card.Type == CardType.MINION && card.Cost <= 3 && card.IsRace(Race.MECHANICAL))
						.ToList();
					for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
					{
						Card choice = M74.RandomOf(g, pool);
						if (choice != null)
							M63.Summon(g, c, s, choice);
					}
				})
			});

			// Eliza's deathrattle installs a permanent board aura for the controller.
			cards["VAC_426"] = new CardDef(new Power
			{
				DeathrattleTask = new AddEnchantmentTask("VAC_426e", EntityType.CONTROLLER)
			});
			cards["VAC_426e"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.BOARD, Effects.Attack_N(1))
			});

			// Treasure rewards require their complete effect set before this sidequest is enabled.
/*// Eudora starts the sidequest; its reward is two sequential Discover choices from the loot pool.
			cards["VAC_464"] = new CardDef(new Power
			{
				PowerTask = new AddCardTo("VAC_464t", EntityType.HAND)
			});
			cards["VAC_464t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					Condition = new SelfCondition(p => p is IPlayable played &&
						played.Card.Class != CardClass.NEUTRAL && played.Card.Class != played.Controller.HeroClass),
					SingleTask = new QuestProgressTask(new CustomTask((g, c, s, t, st) =>
					{
						string[] loot = { "VAC_464t10", "VAC_464t11", "VAC_464t12", "VAC_464t14", "VAC_464t15", "VAC_464t16", "VAC_464t17", "VAC_464t18", "VAC_464t19", "VAC_464t20", "VAC_464t21", "VAC_464t22", "VAC_464t23", "VAC_464t24", "VAC_464t25", "VAC_464t26", "VAC_464t27", "VAC_464t28", "VAC_464t29", "VAC_464t30", "VAC_464t31" };
						Card[] offers = loot.Select(Cards.FromId).Where(card => card != null).OrderBy(card => g.Random.Next()).Take(3).ToArray();
						if (offers.Length > 0)
							Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers, null);
					})
					)
				}
			});

			*/
			// Cursed Souvenir buffs a minion and damages its controller's hero at the start of each turn.
			cards["VAC_944"] = new CardDef(AnyMinionTarget, new Power
			{
				PowerTask = new AddEnchantmentTask("VAC_944e", EntityType.TARGET)
			});
			cards["VAC_944e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.AttackHealth_N(3)),
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new DamageTask(3, EntityType.HERO)
				}
			});

			// Living Prairie summons two Rush Cows only after an Elemental was played last turn.
			cards["WW_024"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (c.NumElementalsPlayedLastTurn <= 0)
						return;
					for (int i = 0; i < 2 && !c.BoardZone.IsFull; i++)
					{
						Minion cow = c.BoardZone.IsFull ? null : Entity.FromCard(c, Cards.FromId("WW_024t")) as Minion;
                        if (cow != null) Generic.SummonBlock(g, cow, -1, s);
						if (cow != null)
							Effects.Rush.ApplyTo(cow);
					}
				})
			});

			// Iceblood Tower repeats for three friendly turn ends and frees its Objective slot on the last tick.
            cards["AV_290"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((g,c,s,t,st) => {
                    ((IPlayable)s).ActivatedTrigger?.Remove();
                    Generic.AddEnchantmentBlock(g,Cards.FromId("AV_290"),(IPlayable)s,c,3);
                }),
                Trigger = new Trigger(TriggerType.TURN_END)
                {
                    SingleTask = new CustomTask((g,c,s,t,st) =>
                    {
                        if (!(s is Enchantment carrier)) return;
                        var selected = M74.RandomOf(g,c.DeckZone.OfType<Spell>().Where(p => p.Card.Id != "AV_290").ToList());
                        if (selected != null)
                        {
                            c.DeckZone.Remove(selected);
                            var target = selected.GetRandomValidTarget();
                            if (selected.Card.RequiresTarget && target == null) c.GraveyardZone.Add(selected);
                            else Generic.CastSpell(c,g,selected,target,selected.Card.ChooseOne ? g.Random.Next(1,3) : -1);
                        }
                        carrier[GameTag.TAG_SCRIPT_DATA_NUM_1]--;
                        ObjectiveMechanics.Counted(carrier);
                        if (carrier[GameTag.TAG_SCRIPT_DATA_NUM_1] <= 0) RemoveEnchantmentTask.Task.Process(g,c,carrier,null);
                    })
                }
            });

            // Refreshing Spring Water draws two cards and refreshes two crystals for each spell drawn.
			cards["BAR_542"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					int spells = 0;
					for (int i = 0; i < 2; i++)
					{
						IPlayable drawn = Generic.Draw(c);
						if (drawn?.Card.Type == CardType.SPELL)
							spells++;
					}
					c.UsedMana = Math.Max(0, c.UsedMana - 2 * spells);
				})
			});

			// Righteous Defense transfers the target's lost stats to a random minion in hand.
			cards["DED_502"] = new CardDef(AnyMinionTarget, new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					if (!(t is Minion target))
						return;
					int attack = target.AttackDamage;
					int health = target.Health;
					target.Damage = 0;
					Effects.SetAttack(1).ApplyTo(target);
					Effects.SetMaxHealth(1).ApplyTo(target);
					Minion recipient = M74.RandomOf(g, c.HandZone.OfType<Minion>().ToList());
					if (recipient == null)
						return;
					Effects.Attack_N(Math.Max(0, attack - 1)).ApplyTo(recipient);
					Effects.Health_N(Math.Max(0, health - 1)).ApplyTo(recipient);
				})
			});

			// Possessed Animancer removes a random Beast from the deck and summons it with Lifesteal.
			cards["DINO_131"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> beasts = c.DeckZone.Where(card => card.Card.Type == CardType.MINION && card.Card.IsRace(Race.BEAST)).ToList();
					IPlayable chosen = M74.RandomOf(g, beasts);
					if (chosen is Minion minion)
					{
						c.DeckZone.Remove(chosen);
						Effects.Lifesteal.ApplyTo(minion);
						Generic.SummonBlock.Invoke(g, minion, -1, s);
					}
				})
			});

			// Claw Machine draws a minion and gives it +3/+3.
			cards["DMF_069"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable drawn = M74.DrawWhere(g, c, card => card.Card.Type == CardType.MINION);
					if (drawn != null)
						M74.Enchant(g, s, drawn, "DMF_069e");
				})
			});
			cards["DMF_069e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(3)) });

			// Bounce Around returns every ordinary friendly minion and makes each cost one this turn.
			cards["ETC_079"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					foreach (Minion minion in c.BoardZone.Where(m => !(m is Location)).ToList())
					{
						Generic.ReturnToHandBlock.Invoke(c, minion);
						if (minion.Zone is HandZone)
							M74.Enchant(g, s, minion, "ETC_079e");
					}
				})
			});
			cards["ETC_079e"] = new CardDef(new Power
			{
				Aura = new ReturnedMinionCost(),
                Trigger = new Trigger(TriggerType.TURN_END) { EitherTurn=true, SingleTask=RemoveEnchantmentTask.Task }
			});

			// Mister Mukla fills the opponent's hand with Bananas.
			cards["ETC_836"] = new CardDef(new Power
			{
				PowerTask = new AddCardTo("EX1_014t", EntityType.OP_HAND, 10)
			});
		}
	}
}





