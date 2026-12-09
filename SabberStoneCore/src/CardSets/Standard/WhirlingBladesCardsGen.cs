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
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M63 = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using M64 = SabberStoneCore.CardSets.Standard.DarkGiftCardsGen;
using M66 = SabberStoneCore.CardSets.Standard.RewindCardsGen;
using M74 = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// family D: special cards and random summons. Rules from the snapshot text and replays
	///
	/// </summary>
	internal static class WhirlingBladesCardsGen
	{
		private static readonly string[] SpareParts =
			{ "PART_007", "PART_006", "PART_005", "PART_001", "PART_003", "PART_002", "PART_004" };

		// ------------------------------------------------------------------
		// "Can be played on either side" (CAP_004 and the Disguised minions of family G: JAIL_442/452/455)
		// ------------------------------------------------------------------

		/// <summary>Card tag DISGUISED: the minion can be played on the opponent's side of the board.</summary>
		internal const GameTag DisguisedTag = (GameTag)4690;

		/// <summary>Entity tag IS_USING_DISGUISED_OPTION: set while a minion is played on the opponent's side.</summary>
		internal const GameTag UsingDisguisedOption = (GameTag)4693;

		internal static bool IsDisguised(Card card) => card[DisguisedTag] > 0;

		/// <summary>True while <paramref name="minion"/> is being played on the opponent's side (its Power sees it).</summary>
		internal static bool OnEnemySide(IEntity minion) => minion[UsingDisguisedOption] > 0;

		/// <summary>
		/// The play options of a Disguised minion: every position of the own board (when it has room) with the plain
		/// task, every position of the opponent's board (when it has room) with a task marked Disguised.
		/// Replays: the minion's CONTROLLER becomes the opponent's before ZONE=PLAY, at the position it was dropped on.
		/// </summary>
		internal static IEnumerable<PlayCardTask> Options(Controller c, IPlayable playable, int subOption, bool skipPrePhase)
		{
			if (!c.BoardZone.IsFull)
				for (int i = 0; i <= c.BoardZone.Count; i++)
					yield return PlayCardTask.Any(c, playable, null, i, subOption, skipPrePhase);
			if (!c.Opponent.BoardZone.IsFull)
				for (int i = 0; i <= c.Opponent.BoardZone.Count; i++)
				{
					PlayCardTask task = PlayCardTask.Any(c, playable, null, i, subOption, skipPrePhase);
					task.Disguised = true;
					yield return task;
				}
		}

		/// <summary>
		/// The marker card the server creates in SETASIDE of the minion's (new) controller after its Power:
		/// "Detected!" (id + "a", played on the friendly side) or "Disguised!" (id + "b", the enemy side).
		/// </summary>
		internal static void PutMarker(IPlayable minion)
		{
			Controller owner = minion.Controller;
			// A mutated offer keeps a generated id (JAIL_EVENT_100t/...) but the marker is defined
			// on the card it was copied from, so resolve the origin before building "id" + "a"/"b".
			Card source = minion.Card;
			int origin = source[GameTag.MODULAR_ENTITY_PART_1];
			if (origin > 0 && minion.Game.ResolveCard(origin) is Card baseCard)
				source = baseCard;
			Card marker;
			try { marker = minion.Game.ResolveCard(source.Id + (OnEnemySide(minion) ? "b" : "a")); }
			catch (System.Collections.Generic.KeyNotFoundException) { return; }
			if (marker == null)
				return;
			Entity.FromCard(owner, marker, new EntityData(), owner.SetasideZone, creator: minion);
		}

		/// <summary>Minions "from the past" (collectible Wild-only cards), optionally of one cost.</summary>
		private static Card[] PastMinions(int cost = -1) => M64.PastPool()
			.Where(p => p.Type == CardType.MINION && Cards.CanGenerate(p) && (cost < 0 || p.Cost == cost)).ToArray();

		/// <summary>The Coin family: the cards the server marks COIN_CARD (the engine's card data has no such tag).</summary>
		internal static bool IsCoin(Card card) => card.Type == CardType.SPELL &&
			(card.Id == "GAME_005" || card.Id == "AT_COIN" || card.Id == "JAIL_504t" || card.Id == "JAIL_EVENT_COIN" ||
			 card.Id.Contains("_COIN"));

		/// <summary>
		/// Flashback: two random 1-Cost minions from the past; both are created first, with Combo each gets +1 Attack
		/// before it enters the board (replays: the TIME_711e enchantments precede the first ZONE=PLAY).
		/// </summary>
		private static ISimpleTask Flashback(bool combo) => new CustomTask((g, c, s, t, st) =>
		{
			Card[] pool = PastMinions(1);
			if (pool.Length == 0)
				return;
			var minions = new List<Minion>();
			for (int i = 0; i < 2; i++)
			{
				g.OnRandomHappened(true);
				var minion = (Minion)Entity.FromCard(c, pool[g.Random.Next(pool.Length)], new EntityData
				{
					{ GameTag.ZONE, (int)Zone.PLAY },
					{ GameTag.DISPLAYED_CREATOR, s.Id }
				});
				if (combo)
					M74.Enchant(g, s, minion, "TIME_711e");
				minions.Add(minion);
			}
			foreach (Minion minion in minions)
				if (!c.BoardZone.IsFull)
					Generic.SummonBlock.Invoke(g, minion, -1, s);
		});

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [WON_115] Blast from the Past - Get 2 Spare Parts. Summon two 1/1 Boom Bots. Shuffle a Bomb into your
			// opponent's deck.
			cards["WON_115"] = new CardDef(SpareParts, new Power
			{
				PowerTask = ComplexTask.Create(
					ComplexTask.GetRandomEntourageCardToHand(),
					ComplexTask.GetRandomEntourageCardToHand(),
					new SummonTask("GVG_110t", 2, SummonSide.SPELL),
					new AddCardTo("BOT_511t", EntityType.OP_DECK))
			});

			// [TIME_029] Ruinous Velocidrake - Rush. Battlecry: Cast a Shred of Time from your deck to summon a copy
			// of this. Without a Shred in the deck nothing is cast and nothing is summoned (replays: 33 games).
			cards["TIME_029"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					IPlayable shred = c.DeckZone.FirstOrDefault(p => p.Card.Id == "TIME_025t");
					if (shred == null || !(s is Minion))
						return;
					c.SetasideZone.Add(c.DeckZone.Remove(shred));
					shred.Power?.PowerTask?.Process(g, c, shred, null);
					new SummonCopyTask(EntityType.SOURCE, side: SummonSide.RIGHT).Process(g, c, s, t, st);
				})
			});

			// [TIME_058] Paltry Flutterwing - Deathrattle: Summon a random 2-Cost minion that is Dormant for 2 turns.
			// The server hangs a visible TIME_058e on the minion and counts its owner's turn starts; the engine's
			// Dormant counter does the same (replays: dies on turn 10, ticks on the owner's turns 11 and 13, wakes on 13).
			cards["TIME_058"] = new CardDef(new Power
			{
				DeathrattleTask = ComplexTask.Create(
					new RandomMinionTask(GameTag.COST, 2),
					new SummonTask(SummonSide.DEATHRATTLE),
					new CustomTask((g, c, s, t, st) =>
					{
						if (st != null && st.Playables.Count > 0 && st.Playables[0] is Minion summoned &&
						    summoned.Zone?.Type == Zone.PLAY)
							DormantMechanics.PutToSleep(summoned, 2);
					}))
			});

			// [TIME_052] Amber Warden - Taunt. Deathrattle: Summon a random minion from the past.
			cards["TIME_052"] = new CardDef(new Power
			{
				DeathrattleTask = new CustomTask((g, c, s, t, st) =>
				{
					Card[] pool = PastMinions();
					if (pool.Length == 0)
						return;
					g.OnRandomHappened(true);
					new SummonTask(SummonSide.DEATHRATTLE, pool[g.Random.Next(pool.Length)]).Process(g, c, s, t, st);
				})
			});

			// [TIME_711] Flashback - Summon two random 1-Cost minions from the past. Combo: With +1 Attack.
			cards["TIME_711"] = new CardDef(new Power
			{
				PowerTask = Flashback(false),
				ComboTask = Flashback(true)
			});
			cards["TIME_711e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			// [CAP_004] Disguised Operator - Can be played on either side. Rush. Deathrattle: Your opponent draws 2
			// cards. Played on the enemy side it belongs to the opponent, so its Deathrattle makes the player draw.
			cards["CAP_004"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => PutMarker((IPlayable)s)),
				DeathrattleTask = ComplexTask.Create(new DrawOpTask(), new DrawOpTask())
			});

			// [WW_415] Wishing Well - After you play a Coin, get a random Legendary minion from another class and
			// set its Cost to (1). Replays: 36 triggers, the minion is never Neutral and never of the owner's class.
			cards["WW_415"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(t is IPlayable played) || !IsCoin(played.Card))
							return;
						Card card = M63.RandomCard(g, p => p.Type == CardType.MINION && p.Rarity == Rarity.LEGENDARY &&
							!Cards.IsClassOrNeutral(p, c.HeroClass));
						IPlayable got = M66.AddToHand(c, s, card);
						if (got != null)
							Effects.SetCost(1).ApplyTo(got);
					})
				}
			});
		}
	}
}
