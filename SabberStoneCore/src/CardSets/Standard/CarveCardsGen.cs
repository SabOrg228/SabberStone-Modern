// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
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

namespace SabberStoneCore.CardSets.Standard
{
	/// <summary>
	/// Carve. Bashana Runetotem (MEND_046) gives three Treants and "carves" Nature spells into them
	/// whose Costs add up to exactly 12. Replays (39 plays): one spell per Treant, always three, the
	/// Costs sum to 12 (9+3+0, 3+1+8, 5+2+5, 4+1+7, ...); a Cost 0 spell is allowed (Innervate, Static Shock), the
	/// spells are Standard Nature spells of every class. The Treant is a Battlecry minion that casts its spell; the
	/// client stores the spell's requirements on the Treant (ADDITIONAL_PLAY_REQS_1 = the spell), so a Treant with
	/// Hex asks for a target and a Treant with Lifebloom does not. A Treant here is a per-game generated card
	/// (<see cref="Game.RegisterGeneratedCard"/>, as Assemble) that carries the spell's target requirements and the
	/// spell in <see cref="CarvedSpell"/>.
	/// </summary>
	internal static class CarveCardsGen
	{
		/// <summary>Card tag of a carved Treant: 1 + the index of its spell in <see cref="NaturePool"/>.</summary>
		internal const GameTag CarvedSpell = (GameTag)93001;
		/// <summary>Entity tag of a carved Treant with a Choose One spell: the option the player picked (1 or 2).</summary>
		internal const GameTag ChosenOption = (GameTag)93002;

		internal const int CarveMana = 12;
		internal const int TreantCount = 3;
		private const int NatureSchool = 4;

		private static readonly Dictionary<FormatType, Card[]> Pools = new Dictionary<FormatType, Card[]>();

		/// <summary>Collectible implemented Nature spells of the format, the pool of the Carve.</summary>
		internal static Card[] NaturePool(FormatType format)
		{
			lock (Pools)
			{
				if (!Pools.TryGetValue(format, out Card[] pool))
					Pools[format] = pool = Cards.FormatTypeCards(format)
						.Where(card => card.Type == CardType.SPELL && card.Collectible && card.Implemented &&
							!card.HideStat && !card.IsQuest && card[GameTag.SPELL_SCHOOL] == NatureSchool)
						.OrderBy(card => card.AssetId).ToArray();
				return pool;
			}
		}

		/// <summary>
		/// Three spells whose Costs add up to <paramref name="mana"/>: uniform over the ordered triples of the pool
		/// (the replays show no preference, and no repeats in 13 fully visible triples; repeats are not excluded).
		/// Null when no triple exists.
		/// </summary>
		internal static Card[] Pick(Game g, Card[] pool, int mana)
		{
			int[] count = new int[mana + 1];
			foreach (Card spell in pool)
				if (spell.Cost >= 0 && spell.Cost <= mana)
					count[spell.Cost]++;
			long total = 0;
			for (int a = 0; a <= mana; a++)
				for (int b = 0; a + b <= mana; b++)
					total += (long)count[a] * count[b] * count[mana - a - b];
			if (total == 0)
				return null;
			g.OnRandomHappened(true);
			long pick = g.Random.Next((int)Math.Min(total, int.MaxValue));
			for (int a = 0; a <= mana; a++)
				for (int b = 0; a + b <= mana; b++)
				{
					int c = mana - a - b;
					long weight = (long)count[a] * count[b] * count[c];
					if (pick >= weight)
					{
						pick -= weight;
						continue;
					}
					long rest = (long)count[b] * count[c];
					return new[]
					{
						Nth(pool, a, (int)(pick / rest)),
						Nth(pool, b, (int)(pick % rest / count[c])),
						Nth(pool, c, (int)(pick % count[c]))
					};
				}
			return null;
		}

		private static Card Nth(Card[] pool, int cost, int n) => pool.Where(card => card.Cost == cost).ElementAt(n);

		/// <summary>The requirements of a Treant: those of the spell that choose its target. A spell that needs a
		/// target is a Battlecry that asks for one when there is one.</summary>
		internal static Dictionary<PlayReq, int> TargetRequirements(Card spell)
		{
			var result = new Dictionary<PlayReq, int>();
			foreach (KeyValuePair<PlayReq, int> req in spell.PlayRequirements)
			{
				if (req.Key == PlayReq.REQ_TARGET_TO_PLAY)
					result[PlayReq.REQ_TARGET_IF_AVAILABLE] = 0;
				else if (req.Key == PlayReq.REQ_MINION_OR_ENEMY_HERO ||
					(req.Key.ToString().Contains("TARGET") && !req.Key.ToString().Contains("CAN_BE_TARGETED")))
					result[req.Key] = req.Value;
			}
			return result;
		}

		/// <summary>The Treant that casts <paramref name="spell"/>, registered for this game. A Choose One spell makes
		/// a Choose One Treant: its two options are copies of the spell's options with the Treant's target rules, so the
		/// player picks the option when playing the Treant.</summary>
		internal static Card TreantFor(Game g, Card spell)
		{
			Card basis = Cards.FromId("MEND_046t");
			int index = Array.IndexOf(NaturePool(g.FormatType), spell);
			var tags = new Dictionary<GameTag, int>(basis.Tags) { [CarvedSpell] = index + 1 };
			string[] options = new string[0];
			if (spell.ChooseOne)
			{
				tags[GameTag.CHOOSE_ONE] = 1;
				string[] ids = spell.Entourage?.Length == 2 ? spell.Entourage : new[] { spell.Id + "a", spell.Id + "b" };
				options = ids.Select(id => OptionFor(g, Cards.FromId(id))).ToArray();
			}
			var cardTags = tags.Select(pair => new Tag(pair.Key, pair.Value)).ToList();
			string text = "<b>Battlecry:</b> Cast " + spell.Name + ".";
			cardTags.Add(new Tag(GameTag.CARDNAME, basis.Name ?? basis.Id));
			cardTags.Add(new Tag(GameTag.CARDTEXT, text));
			var refs = basis.RefTags.Select(pair => new Tag(pair.Key, pair.Value)).ToArray();
			var result = new Card(basis.Id, basis.AssetId, cardTags.ToArray(), TargetRequirements(spell), options, refs);
			result.Text = text;
			result.Power = basis.Power;
			result.Implemented = true;
			return g.RegisterGeneratedCard(result);
		}

		/// <summary>An option of a Choose One spell with the target rules of a Treant (the Power stays with the Treant).</summary>
		private static string OptionFor(Game g, Card option)
		{
			var tags = option.Tags.Select(pair => new Tag(pair.Key, pair.Value)).ToList();
			tags.Add(new Tag(GameTag.CARDNAME, option.Name ?? option.Id));
			tags.Add(new Tag(GameTag.CARDTEXT, option.Text ?? ""));
			var refs = option.RefTags.Select(pair => new Tag(pair.Key, pair.Value)).ToArray();
			var result = new Card(option.Id, option.AssetId, tags.ToArray(), TargetRequirements(option),
				new string[0], refs);
			result.Text = option.Text;
			result.Implemented = true;
			return g.RegisterGeneratedCard(result).Id;
		}

		private static void Carve(Game g, Controller c, IEntity source)
		{
			Card[] spells = Pick(g, NaturePool(g.FormatType), CarveMana);
			if (spells == null)
				return;
			foreach (Card spell in spells)
			{
				IPlayable treant = Entity.FromCard(c, TreantFor(g, spell));
				treant[GameTag.DISPLAYED_CREATOR] = source.Id;
				Generic.AddHandPhase.Invoke(c, treant);
			}
		}

		/// <summary>The Treant casts its spell on the chosen target. A spell that needs a target is not cast when
		/// there is none (the Treant is still played).</summary>
		private static void CastCarved(Game g, Controller c, IEntity source, IPlayable target)
		{
			var treant = (IPlayable)source;
			if (treant.Card[CarvedSpell] == 0)
				return;
			Card card = NaturePool(g.FormatType)[treant.Card[CarvedSpell] - 1];
			ICharacter victim = target as ICharacter;
			if (card.MustHaveTargetToPlay && victim == null)
				return;
			var spell = (Spell)Entity.FromCard(c, card, new EntityData { { GameTag.CREATOR, source.Id } });
			c.SetasideZone.Add(spell);
			if (spell.IsSecret && c.SecretZone.IsFull)
			{
				c.GraveyardZone.Add(spell);
				return;
			}
			Generic.CastSpell.Invoke(c, g, spell, victim, card.ChooseOne ? treant[ChosenOption] : -1);
		}

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			// [MEND_046] Bashana Runetotem - Battlecry: Get three 2/2 Treants. Carve 12 Mana worth of Nature spells into them.
			cards["MEND_046"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => Carve(g, c, s))
			});
			// [MEND_046t] Treant - Battlecry: Cast {0}. (the carved spell; a plain Treant casts nothing)
			cards["MEND_046t"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((g, c, s, t, st) => CastCarved(g, c, s, t))
			});
		}
	}
}
