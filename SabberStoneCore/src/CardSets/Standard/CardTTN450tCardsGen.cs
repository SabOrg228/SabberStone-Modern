// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using D = SabberStoneCore.CardSets.Standard.WhirlingBladesCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using M85 = SabberStoneCore.CardSets.Standard.BreakingOutMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// family G: deck, combat and triggers. Rules from the snapshot text and replays
	///
	/// </summary>
	internal static class CardTTN450tCardsGen
	{
		private const int Fel = 7;   // SPELL_SCHOOL tag value (SpellSchoolMetadata)

		private static readonly string[] Plagues = { "TTN_450t", "TTN_450t2", "TTN_450t3" };

		private static readonly Dictionary<PlayReq, int> MinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }
		};

		private static readonly Dictionary<PlayReq, int> EnemyMinionTarget = new Dictionary<PlayReq, int>
		{
			{ PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 }, { PlayReq.REQ_ENEMY_TARGET, 0 }
		};

		private static void ShuffleCard(Controller owner, IEntity source, string cardId) =>
			Generic.ShuffleIntoDeck.Invoke(owner, (IPlayable)source, Entity.FromCard(owner, Cards.FromId(cardId)));

		/// <summary>The minion's current controller: the opponent of the player when it was played on the enemy side.</summary>
		private static Controller Owner(IEntity minion) => ((IPlayable)minion).Controller;

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [JAIL_442] Disguised Doctor - Can be played on either side. Deathrattle: Shuffle 4 Blights into your deck.
			// "Your" is the controller at death: a minion played on the enemy side belongs to the opponent (replays).
			cards["JAIL_442"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => D.PutMarker((IPlayable)s)),
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 4; i++)
						ShuffleCard(c, s, "JAIL_443t");
				})
			});

			// [JAIL_452] Disguised Detective - Can be played on either side. Overload that player for (2).
			// The Overload goes to the minion's controller (Actions/PlayCard.cs: OverloadBlock; replays: 3 plays).
			cards["JAIL_452"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => D.PutMarker((IPlayable)s))
			});

			// [JAIL_455] Disguised Watchman - Can be played on either side. Battlecry: Deal 1 damage to all other
			// friendly minions, twice. Friendly to the minion's controller (replays: the enemy side hits the opponent's board).
			cards["JAIL_455"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					D.PutMarker((IPlayable)s);
					Controller owner = Owner(s);
					for (int i = 0; i < 2; i++)
						foreach (Minion m in owner.BoardZone.GetAll().Where(m => m != s && !(m is Location) && M85.Alive(m)).ToList())
							M85.Hit(s, m, 1, false);
				})
			});

			// [TTN_450] Distressed Kvaldir - Deathrattle: Shuffle two random Plagues into your opponent's deck.
			// Replays: the two Plagues are picked independently (both the same in 4 of 6 games).
			cards["TTN_450"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 2; i++)
					{
						g.OnRandomHappened(true);
						ShuffleCard(c.Opponent, s, Plagues[g.Random.Next(Plagues.Length)]);
					}
				})
			});

			// [ONY_034] Curse of Agony - Shuffle three Agonies into the opponent's deck.
			cards["ONY_034"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					for (int i = 0; i < 3; i++)
						ShuffleCard(c.Opponent, s, "ONY_034t");
				})
			});
			// [ONY_034t] Agony - Casts When Drawn: Take Fatigue damage (replays: the drawer's FATIGUE counter 4, 5, 6, 7).
			cards["ONY_034t"] = new CardDef(new Power
			{
				TopdeckTask = new CustomTask((g, c, s, t, st) =>
				{
					int fatigue = c.Hero.Fatigue == 0 ? 1 : c.Hero.Fatigue + 1;
					Generic.DamageCharFunc.Invoke(c.Hero, c.Hero, fatigue, false);
				})
			});

			// [CS3_020] Illidari Inquisitor - Rush. After your hero attacks an enemy, this attacks it too.
			// Replays: it also attacks an enemy hero (the Rush limit does not apply to the extra attack).
			cards["CS3_020"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_ATTACK)
				{
					TriggerSource = TriggerSource.HERO,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion inquisitor) || inquisitor.Zone?.Type != Zone.PLAY || !M85.Alive(inquisitor))
							return;
						if (!(g.CurrentEventData?.EventTarget is ICharacter target) || !M85.Alive(target) ||
						    target.Controller == c || !(target is Hero || target.Zone?.Type == Zone.PLAY))
							return;
						EventMetaData outer = g.CurrentEventData;
						try
						{
							Generic.AttackBlock.Invoke(c, inquisitor, target, true, false);
						}
						finally
						{
							g.CurrentEventData = outer;
						}
					})
				}
			});

			// [EDR_540] Twisted Webweaver - Whenever you play another minion you've already played, draw a card.
			// The play history already holds the current play, so "already played" means two or more entries
			// (the same rule as the Assemble half, T/AssembleDonorsTest).
			cards["EDR_540"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					OwnerCondition = (owner, sender) => sender is Minion played && played != owner &&
						owner.Controller.PlayHistory.Count(h => h.SourceCard.Id == played.Card.Id) > 1,
					SingleTask = new DrawTask(1)
				}
			});

			// [AV_218] Mass Polymorph - Transform all minions into 1/1 Sheep.
			cards["AV_218"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					Card sheep = Cards.FromId("AV_218t");
					foreach (Minion m in c.BoardZone.GetAll().Concat(c.Opponent.BoardZone.GetAll()).Where(m => !(m is Location)).ToList())
						Generic.TransformBlock(m.Controller, sheep, m);
				})
			});
			cards["AV_218t"] = new CardDef();

			// [WORK_043] Travelmaster Dungar - Battlecry: Summon three minions from your deck that are from different
			// expansions. Replays: five summons of three, each of three different sets (Classic, TGT, Titans, ...).
			cards["WORK_043"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					var sets = new HashSet<CardSet>();
					for (int i = 0; i < 3 && !c.BoardZone.IsFull; i++)
					{
						IPlayable pick = M74.RandomOf(g, c.DeckZone.Where(p =>
							p is Minion && !sets.Contains(p.Card.Set)).ToList());
						if (pick == null)
							return;
						sets.Add(pick.Card.Set);
						Generic.SummonBlock(g, (Minion)c.DeckZone.Remove(pick), -1, s);
					}
				})
			});

			// [AV_286] Felwalker - Taunt. Battlecry: Cast the highest Cost Fel spell from your hand.
			cards["AV_286"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					List<IPlayable> spells = c.HandZone.Where(p => p is Spell && p.Card[GameTag.SPELL_SCHOOL] == Fel).ToList();
					if (spells.Count == 0)
						return;
					int top = spells.Max(p => p.Card.Cost);
					var spell = (Spell)M74.RandomOf(g, spells.Where(p => p.Card.Cost == top).ToList());
					ICharacter target = spell.Card.MustHaveTargetToPlay ? spell.GetRandomValidTarget() : null;
					if (spell.Card.MustHaveTargetToPlay && target == null)
						return;
					Generic.RemoveFromZone(c, spell);
					Generic.CastSpell.Invoke(c, g, spell, target, 0);
				})
			});

			// [REV_515] Orion, Mansion Manager - After a friendly Secret is revealed, cast a different Mage Secret and
			// gain +2/+2. Replays: the new Secret is created in the Secret zone and Orion gets REV_515e.
			cards["REV_515"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.SECRET_REVEALED)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!c.SecretZone.IsFull)
						{
							int[] taken = c.SecretZone.Select(secret => secret.Card.AssetId).ToArray();
							int revealed = t?.Card.AssetId ?? 0;
							Card[] pool = Cards.FormatTypeClassCards(g.FormatType)[CardClass.MAGE]
								.Where(card => card.IsSecret && card.AssetId != revealed && !taken.Contains(card.AssetId)).ToArray();
							if (pool.Length > 0)
							{
								g.OnRandomHappened(true);
								var secret = (Spell)Entity.FromCard(c, pool[g.Random.Next(pool.Length)]);
								Generic.CastSpell(c, g, secret, null, 0);
							}
						}
						Generic.AddEnchantmentBlock(g, Cards.FromId("REV_515e"), (IPlayable)s, s);
					})
				}
			});
			cards["REV_515e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });

			// [RLK_538] Devourer of Souls - After a friendly minion dies, gain its Deathrattle. Replays: one
			// Devoured Soul (RLK_538e) per death, capturing the dead minion.
			cards["RLK_538"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(s is Minion devourer) || devourer.Zone?.Type != Zone.PLAY ||
						    !(t is Minion dead) || dead == s || dead is Location || dead.Card.Power?.DeathrattleTask == null)
							return;
						Generic.AddEnchantmentBlock(g, Cards.FromId("RLK_538e"), devourer, devourer, -1, -1, dead.Id);
					})
				}
			});
			cards["RLK_538e"] = cards["DRG_031e"];

			// [TSC_056] Volcanomancy - Choose a minion. When it dies, deal 3 damage to all other minions.
			// Replay: the chosen minion gets Explosive (TSC_056e) and a Deathrattle.
			cards["TSC_056"] = new CardDef(MinionTarget, new Power
			{
				PowerTask = new AddEnchantmentTask("TSC_056e", EntityType.TARGET)
			});
			cards["TSC_056e"] = new CardDef(new Power
			{
				DeathrattleTask = new DamageTask(3, EntityType.ALLMINIONS)
			});

			// [MIS_714] Funhouse Mirror - Summon a copy of an enemy minion. It attacks the original.
			cards["MIS_714"] = new CardDef(EnemyMinionTarget, new Power
			{
				PowerTask = ComplexTask.Create(
					new SummonCopyTask(EntityType.TARGET, addToStack: true),
					new CustomTask((g, c, s, t, st) =>
					{
						if (!(st.Playables?.FirstOrDefault() is Minion copy) || !M85.Alive(copy) ||
						    !(t is Minion original) || !M85.Alive(original) || original.Zone?.Type != Zone.PLAY)
							return;
						EventMetaData outer = g.CurrentEventData;
						try
						{
							Generic.AttackBlock.Invoke(c, copy, original, true, false);
						}
						finally
						{
							g.CurrentEventData = outer;
						}
					}))
			});

			// [REV_946] Steamcleaner - the same card as CORE_REV_946 .
			cards["REV_946"] = cards["CORE_REV_946"];
		}
	}
}
