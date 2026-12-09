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
using Board = SabberStoneCore.CardSets.Standard.StrangeEnergyMinionsCardsGen;
using Pools = SabberStoneCore.CardSets.Standard.GoldwingMinionsCardsGen;
using DeckEffects = SabberStoneCore.CardSets.Standard.EmeraldDreamMechanics;

namespace SabberStoneCore.CardSets.Standard
{
	internal static class WondersCardsGen
	{
		private static readonly string[] Epochs = { "WON_041t", "WON_041t2", "WON_041t3", "WON_041t4" };

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["WC_803"] = SpellOrBattlecry(new CustomTask((g, c, s, t, st) =>
			{
				if (c.AmountHealedThisTurn > 0)
					DeckEffects.DiscoverFromDeck(g, c, s, p => p is Spell, null);
			}));
			cards["WC_806"] = new CardDef(new Power
			{
				Aura = new AdaptiveCostEffect(p =>
					2 * (Board.Row(p.Controller.Opponent).Count(m => m.IsFrozen && !m.Untouchable && !m.IsDead) +
						(p.Controller.Opponent.Hero.IsFrozen ? 1 : 0)))
			});
			cards["WON_015"] = SpellOrBattlecry(new CustomTask((g, c, s, t, st) =>
				TitansBatchACardsGen.GrantChooseBothThisTurn(c)));
			AddImposter(cards, "WON_026", GameTag.POISONOUS, EffectOperator.SET);
			AddImposter(cards, "WON_039", GameTag.SPELLPOWER, EffectOperator.ADD);
			AddImposter(cards, "WON_077", GameTag.STEALTH, EffectOperator.SET);

			cards["WON_041"] = SpellOrBattlecry(new CustomTask((g, c, s, t, st) =>
				Generic.CreateChoiceCards(c, s, null, ChoiceType.GENERAL, ChoiceAction.CAST,
					Epochs.Select(Cards.FromId).ToArray(), new CustomTask((game, player, source, chosen, stack) =>
					{
						foreach (string id in Epochs.Where(id => id != chosen.Card.Id))
							Generic.ShuffleIntoDeck(player, source, Entity.FromCard(player, Cards.FromId(id)));
					}))));
			cards["WON_041t"] = SpellOrBattlecry(GenerateTwo(c =>
				c.Type == CardType.MINION && c.Rarity == Rarity.LEGENDARY));
			cards["WON_041t2"] = SpellOrBattlecry(new AddEnchantmentTask("WON_041t2e", EntityType.MINIONS));
			cards["WON_041t2e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });
			cards["WON_041t3"] = SpellOrBattlecry(GenerateTwo(c => c.Type == CardType.SPELL));
			cards["WON_041t4"] = SpellOrBattlecry(new DamageTask(2, EntityType.ENEMIES, true));

			cards["WON_051"] = SpellOrBattlecry(new CustomTask((g, c, s, t, st) =>
			{
				var minions = c.HandZone.OfType<Minion>().Where(m => m.Card.Type == CardType.MINION).ToList();
				for (int bonus = 4; bonus > 0 && minions.Count > 0; bonus--)
				{
					Minion picked = Board.RandomOf(g, minions);
					Board.Enchant(g, s, picked, "WON_051e", bonus);
					minions.Remove(picked);
				}
			}));
			cards["WON_051e"] = new CardDef(new Power { Enchant = Enchants.Enchants.AddAttackHealthScriptTag });

			cards["WON_078"] = SpellOrBattlecry(new CustomTask(JadeTelegram));
			ISimpleTask gong = new CustomTask((g, c, s, t, st) => Pools.Summon(g, c.Opponent, s, Cards.FromId("WON_079t")));
			cards["WON_079"] = new CardDef(new Power
			{
				PowerTask = gong,
				ComboTask = ComplexTask.Create(gong, new CustomTask((g, c, s, t, st) =>
				{
					var minion = (Minion)s;
					minion.IsRush = true;
					if (minion.IsExhausted && minion.NumAttacksThisTurn == 0)
					{
						minion.AttackableByRush = true;
						minion.IsExhausted = false;
						g.RushMinions.Add(minion.Id);
					}
				}))
			});
			cards["WON_079t"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TAKE_DAMAGE)
				{
					TriggerSource = TriggerSource.SELF,
					SingleTask = new CustomTask((g, c, s, t, st) =>
					{
						int count = c.Opponent.BoardZone.MaxSize - c.Opponent.BoardZone.Count;
						for (int i = 0; i < count && !c.Opponent.BoardZone.IsFull; i++)
							Pools.Summon(g, c.Opponent, s, Cards.FromId("WON_079t2"));
					})
				}
			});
			cards["WON_091"] = SpellOrBattlecry(new CustomTask((g, c, s, t, st) =>
			{
				foreach (string id in new[] { "CS2_050", "CS2_051", "CS2_052", "NEW1_009", "CS2_058" })
					Pools.Summon(g, c, s, Cards.FromId(id));
			}));
			cards["CS2_058"] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_END)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = new CustomTask((g, c, s, t, st) =>
						Board.Enchant(g, s, Board.RandomOf(g, Board.Row(c).Where(m => m != s).ToArray()), "CS2_058e"))
				}
			});
			cards["CS2_058e"] = new CardDef(new Power { Enchant = new Enchant(Effects.Attack_N(1)) });

			cards["WON_141"] = cards["CORE_WON_141"];
			cards["WON_142"] = SpellOrBattlecry(new CustomTask((g, c, s, t, st) =>
				BarakKodobaneCardsGen.BuffMenagerie(g, c, s, "WON_142e")));
			cards["WON_142e"] = new CardDef(new Power { Enchant = new Enchant(Effects.AttackHealth_N(2)) });
			cards["WON_144"] = new CardDef();
		}

		private static CardDef SpellOrBattlecry(ISimpleTask task) => new CardDef(new Power { PowerTask = task });

		private static ISimpleTask GenerateTwo(System.Func<Card, bool> eligible) =>
			new CustomTask((g, c, s, t, st) =>
			{
				Card[] pool = Pools.FormatPool(g).Where(eligible).ToArray();
				for (int n = 0; n < 2 && !c.HandZone.IsFull; n++)
					DeckEffects.AddCopy(c, s, Board.RandomOf(g, pool));
			});

		private static void AddImposter(IDictionary<string, CardDef> cards, string id, GameTag bonus, EffectOperator op)
		{
			string enchantment = id + "e2";
			var shift = new CustomTask((g, c, s, t, st) =>
			{
				IPlayable card = (s is Enchantment attached ? attached.Target : s) as IPlayable;
				if (card == null || card.Zone != c.HandZone)
					return;
				int cost = Cards.FromId(id).Cost;
				Card replacement = Board.RandomOf(g, Pools.FormatPool(g)
					.Where(candidate => candidate.Type == CardType.MINION && candidate.Cost == cost).ToArray());
				if (replacement == null)
					return;
				IPlayable changed = Generic.ChangeEntityBlock(c, card, replacement, true);
				Board.Enchant(g, changed, changed, enchantment);
			});
			cards[id] = new CardDef(new Power
			{
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerActivation = TriggerActivation.HAND,
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = shift
				}
			});
			cards[enchantment] = new CardDef(new Power
			{
				Enchant = new Enchant(bonus, op, 1),
				Trigger = new Trigger(TriggerType.TURN_START)
				{
					TriggerSource = TriggerSource.FRIENDLY,
					SingleTask = shift
				}
			});
		}

		private static void JadeTelegram(Game game, Controller c, IEntity source, IPlayable target, TaskStack stack)
		{
			var held = c.Opponent.HandZone.ToList();
			if (held.Count == 0)
			{
				ComplexTask.SummonJadeGolem(SummonSide.SPELL).Process(game, c, source, null, stack);
				return;
			}
			var offers = new List<int>();
			while (held.Count > 0 && offers.Count < 3)
			{
				IPlayable card = Board.RandomOf(game, held);
				offers.Add(card.Id);
				held.Remove(card);
			}
			Generic.QueueChoice(c, new Choice(c)
			{
				ChoiceType = ChoiceType.GENERAL,
				ChoiceAction = ChoiceAction.STACK,
				Choices = offers,
				SourceId = source.Id,
				AfterChooseTask = new CustomTask((g, player, s, picked, st) =>
				{
					Controller opponent = player.Opponent;
					if (picked.Zone == opponent.HandZone && !opponent.DeckZone.IsFull)
					{
						opponent.HandZone.Remove(picked);
						Generic.ShuffleIntoDeck(opponent, s, picked);
					}
					ComplexTask.SummonJadeGolem(SummonSide.SPELL).Process(g, player, s, null, st);
				})
			});
		}

	}
}
