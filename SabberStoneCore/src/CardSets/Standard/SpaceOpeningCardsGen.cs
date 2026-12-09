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

namespace SabberStoneCore.CardSets.Standard
{
	internal static class SpaceOpeningCardsGen
	{
		private const GameTag ProtossSpellsCast = (GameTag)125501;
		private const GameTag BabaNagaReady = (GameTag)125502;
		private const int HolySchool = 5;

		internal static void AddAll(IDictionary<string, CardDef> cards)
		{
			cards["SC_758"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, player, source, target, stack) =>
				{
					var hit = new DamageTask(source.Card[GameTag.TAG_SCRIPT_DATA_NUM_1] + player[ProtossSpellsCast], EntityType.ENEMIES);
					hit.Process(game, player, source, target, stack);
					game.DeathProcessingAndAuraUpdate();
					if (game.State == State.RUNNING && !player.Opponent.Hero.IsDead)
						hit.Process(game, player, source, target, stack);
				})
			});
			cards["YOP_035"] = new CardDef();
			cards["SC_760"] = new CardDef(new Dictionary<PlayReq, int>
			{
				[PlayReq.REQ_TARGET_TO_PLAY] = 0,
				[PlayReq.REQ_MINION_TARGET] = 0
			}, new Power
			{
				PowerTask = ComplexTask.Create(new DamageTask(5, EntityType.TARGET, true),
					new CustomTask((game, player, source, target, stack) =>
						BreakingOutMechanics.AddToHand(player, source, GoldwingMinionsCardsGen.RandomCard(game,
							card => card.Type == CardType.SPELL && StarCraftCardsGen.IsProtoss(card)))))
			});
			cards["SC_761"] = new CardDef(new Power
			{
				PowerTask = Blink(false),
				ComboTask = Blink(true)
			});
			cards["SC_763"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, player, source, target, stack) =>
				{
					const int mana = 4;
					if (source is not Minion minion || player.RemainingMana < mana)
						return;
					int temporary = System.Math.Min(player.TemporaryMana, mana);
					player.TemporaryMana -= temporary;
					player.UsedMana += mana - temporary;
					player.TotalManaSpentThisGame += mana;
					Generic.NotifyManaSpent(player, minion, mana);
					Generic.AddEnchantmentBlock(game, Cards.FromId("SC_763e"), minion, minion,
						minion.AttackDamage, minion.Health);
				})
			});
			cards["SC_763e"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.Attack_N(0), Effects.Health_N(0)) { UseScriptTag = true }
			});
			cards["SC_765"] = new CardDef(new Power
			{
				PowerTask = new DamageTask(2, EntityType.ENEMIES),
				Trigger = SoulFragmentCardsGen.TemplarMerge()
			});
			cards["TSC_017"] = new CardDef(new Dictionary<PlayReq, int>
			{
				[PlayReq.REQ_TARGET_IF_AVAILABLE] = 0
			}, new Power
			{
				TargetingCondition = new SelfCondition(card => card[BabaNagaReady] != 0),
				PowerTask = new DamageTask(3, EntityType.TARGET)
			});
			cards["TSC_020"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, player, source, target, stack) =>
				{
					Spell[] friendly = player.HandZone.OfType<Spell>().ToArray();
					Spell[] enemy = player.Opponent.HandZone.OfType<Spell>().ToArray();
					if (friendly.Length == 0 || enemy.Length == 0)
						return;
					game.OnRandomHappened(friendly.Length > 1 || enemy.Length > 1);
					Spell first = friendly[game.Random.Next(friendly.Length)];
					Spell second = enemy[game.Random.Next(enemy.Length)];
					int firstCost = first.Cost;
					int secondCost = second.Cost;
					Card enchantment = Cards.FromId("TSC_020e2");
					Generic.AddEnchantmentBlock(game, enchantment, (IPlayable)source, first, secondCost);
					Generic.AddEnchantmentBlock(game, enchantment, (IPlayable)source, second, firstCost);
				})
			});
			cards["TSC_020e2"] = new CardDef(new Power
			{
				Enchant = new Enchant(Effects.SetCost(0)) { UseScriptTag = true }
			});
			cards["TSC_034"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, player, source, target, stack) =>
					StarCraftCardsGen.DrawMatching(game, player, 3,
						card => card.Type == CardType.MINION && card.IsRace(Race.MURLOC)))
			});
			cards["TSC_060"] = new CardDef(new Power
			{
				PowerTask = new CustomTask((game, player, source, target, stack) =>
				{
					if (source is Minion sunfish && player.HandZone.OfType<Spell>().Any(
							spell => spell.Card[GameTag.SPELL_SCHOOL] == HolySchool))
					{
						sunfish.HasTaunt = true;
						sunfish.HasDivineShield = true;
					}
				})
			});
		}

		private static CustomTask Blink(bool combo) => new CustomTask((game, player, source, target, stack) =>
		{
			IPlayable drawn = StarCraftCardsGen.DrawMatching(game, player, 1,
				card => card.Type == CardType.MINION && StarCraftCardsGen.IsProtoss(card)).FirstOrDefault();
			if (combo && drawn != null)
				Effects.ReduceCost(2).ApplyTo(drawn);
		});

		internal static void OnSpellCast(Controller player, Spell spell)
		{
			if (StarCraftCardsGen.IsProtoss(spell.Card))
				player[ProtossSpellsCast]++;
			foreach (IPlayable card in player.HandZone)
				if (card.Card.Id == "TSC_017" && card[BabaNagaReady] == 0)
					card[BabaNagaReady] = 1;
		}

		internal static void OnEnterHand(IPlayable card)
		{
			if (card.Card.Id == "TSC_017")
				card.NativeTags.Remove(BabaNagaReady);
		}
	}
}
