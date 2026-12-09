// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using M64 = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;
using M86 = SabberStoneCore.CardSets.Standard.CataclysmMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// the last three Tourists of Island Vacation. Tourist (tag 3228) is a deck-building rule, in play
	/// they are ordinary minions . VAC_503 needs the doubled Deathrattle of the controller
	/// (<see cref="Controller.ExtraDeathrattle"/>), VAC_336 a Discover from the Hero cards of the engine, VAC_450 a
	/// summon from the format pool.
	/// </summary>
	internal static class SummonerDarkmarrowTouristCardsGen
	{
		/// <summary>
		/// Replays of Maestra offer Hero cards of Wild-only sets (AV_204, AV_207, AV_206, AV_113, AV_200, AV_202,
		/// TRL_065, ICC_481, BOT_238, ICC_834); the engine's own Standard set list is older than the real one, so it is
		/// not used as a filter. Hero cards are not part of the usual card pools (<see cref="Cards.AllWild"/>).
		/// </summary>
		internal static IEnumerable<Card> HeroPastPool(Controller controller)
		{
			int factions = controller.StartingStarCraftFactions |
				StarCraftCardsGen.FactionMask(controller.Hero.Card);
			foreach (Card card in Cards.All)
			{
				if (card.Type != CardType.HERO || !card.Collectible || card.Cost <= 0 || card.Id.StartsWith("HERO_"))
					continue;
				// Patch 31.2 removes Galakrond from Maestra. Patch 31.4 gates StarCraft generation by faction.
				if (Actions.InvokeMechanics.IsGalakrond(card.Id))
					continue;
				int faction = StarCraftCardsGen.FactionMask(card);
				if (faction == 0 || (factions & faction) != 0)
					yield return card;
			}
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [VAC_503] Summoner Darkmarrow - Death Knight Tourist. Your Deathrattles trigger twice.
			// After you play a Deathrattle minion, destroy it.
			// The doubling is the controller aura EXTRA_DEATHRATTLES_BASE read where a Deathrattle is activated
			// (Game.GraveYard, Hero.RemoveWeapon, Location.Destroy, Enchantment.Remove, ActivateDeathrattleTask).
			// Replays: the trigger runs after the Power block of the played minion, flags it TO_BE_DESTROYED,
			// the DEATHS block follows and the Deathrattle fires in two TRIGGER blocks.
			cards["VAC_503"] = new CardDef(new Power
			{
				Aura = new Aura(AuraType.CONTROLLER, new Effect(GameTag.EXTRA_DEATHRATTLES_BASE, EffectOperator.SET, 1)),
				Trigger = new Trigger(TriggerType.AFTER_PLAY_MINION)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (g.CurrentEventData?.EventSource is Minion played && played != s &&
						    played.Zone == c.BoardZone && played.HasDeathrattle && !played.ToBeDestroyed)
							played.Destroy();
					})
				}
			});

			// [VAC_336] Maestra, Mask Merchant - Warlock Tourist. Battlecry: Discover a Hero card from the past
			// (from another class). Replays: three offers, Hero cards of classes other than the player's, two of the
			// same class may appear together; the pick goes to the hand.
			cards["VAC_336"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) =>
				{
					CardClass own = c.HeroClass;
					Card[] offers = M64.DiscoverChoices(g, c, p => !Cards.IsClassCard(p, own), anyClass: true,
						pool: HeroPastPool(c));
					if (offers.Length == 0)
						return;
					Generic.CreateChoiceCards.Invoke(c, s, null, ChoiceType.GENERAL, ChoiceAction.HAND, offers, null);
				})
			});

			// [VAC_450] Carefree Cookie - Demon Hunter Tourist. After a friendly minion dies, summon a random minion
			// that costs (1) more. recorded games: Risky Skipper (1) died, Painted Canvasaur (2) appeared in the
			// place of the dead minion (leftmost of a board of three; the replay does not tell the two apart).
			cards["VAC_450"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.DEATH)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						if (!(t is Minion dead) || dead.Card.Type != CardType.MINION ||
						    c.BoardZone.IsFull)
							return;
						int cost = dead.Cost + 1;
						Card next = M86.RandomMinion(g, p => p.Cost == cost);
						if (next == null)
							return;
						var minion = (Minion)Entity.FromCard(c, next, new EntityData
						{
							{ GameTag.ZONE, (int)Zone.PLAY },
							{ GameTag.DISPLAYED_CREATOR, s.Id }
						});
						Generic.SummonBlock.Invoke(g, minion, System.Math.Min(dead.LastBoardPosition, c.BoardZone.Count), s);
					})
				}
			});
		}
	}
}
