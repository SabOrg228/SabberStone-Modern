#region copyright
// SabberStone, Hearthstone Simulator in C# .NET Core
// Copyright (C) 2017-2019 SabberStone Team, darkfriend77 & rnilva
//
// SabberStone is free software: you can redistribute it and/or modify
// it under the terms of the GNU Affero General Public License as
// published by the Free Software Foundation, either version 3 of the
// License.
// SabberStone is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU Affero General Public License for more details.
#endregion
using System;
using System.Text;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SpellMechanics = SabberStoneCore.CardSets.Standard.SpellMechanics;

namespace SabberStoneCore.Actions
{
    public static partial class Generic
    {
	    public static Action<Controller, Game, Spell, ICharacter, int> CastSpell
		    => delegate(Controller c, Game game, Spell spell, ICharacter target, int chooseOne)
		    {
				spell.LastCastChoice=chooseOne;
				// Runic Carvings only overloads when the Rush option resolves.
				bool skipOverload = spell.Card.Id == "SCH_612" && chooseOne == 1 &&
					!c.ChooseBoth && spell[GameTag.CHOOSE_BOTH] == 0;
				if (game.Logging)
				{
					var sb = new StringBuilder();
					sb.Append("Spell ");
					sb.Append(spell);
					sb.Append(" is cast");
					if (target != null)
					{
						sb.Append(" to ");
						sb.Append(target);
					}
					sb.Append(".");
					if (chooseOne > 0)
						sb.Append($"(ChooseOne: {{{chooseOne}}}.)");

					game.Log(LogLevel.INFO, BlockType.PLAY, "CastSpell", sb.ToString());
				}

				game.TaskQueue.StartEvent();
				if (c == game.CurrentPlayer) c.SpellCastThisOwnTurn = true;
				if (spell.Card[GameTag.SPELL_SCHOOL] == 5)
				{
					c.NumHolySpellsCast++;
					c.LastHolySpellCastTurn = game.Turn;
				}
			    // A random cast (Tess, Puzzle Box, Yogg) of a sixth secret, a second quest or an active sidequest has
			    // no effect; from hand such a spell is not playable (Spell.IsPlayableByPlayer). Regression:, s130393,.
			    bool cannotCast = (spell.IsSecret || spell.IsQuest || spell.IsSidequest || spell.IsObjective) && !c.SecretZone.CanAdd(spell);
			    Minion[] additionalTargets = cannotCast ? Array.Empty<Minion>() : SpellMechanics.ConsumeConductivity(spell, target);
			    if (!cannotCast && spell.Card[GameTag.SPELL_SCHOOL] == 5)
				    c.HolySpellsCastThisTurn.Add(spell.Card);
			    if (!cannotCast)
				    {
                    if (spell.Card[GameTag.SPELL_SCHOOL] > 0)
                        c.SchoolSpellsCast.Add(spell.Card);
                    CardSets.Standard.SunkenCardsGen.RecordHeldSpell(c, spell);
                    CardSets.Standard.PerilsMechanicsCardsGen.GrantSpellLifesteal(spell);
                    CardSets.Standard.PerilsReplayCardsGen.RecordSpell(spell, target);
                    CardSets.Standard.LightOfTheNewMoonCardsGen.RecordSpellSchool(c, spell.Card[GameTag.SPELL_SCHOOL]);
                    CardSets.Standard.SkittishSaucierCardsGen.RecordSpellCast(c, spell, target, chooseOne);
                    CardSets.Standard.SpaceOpeningCardsGen.OnSpellCast(c, spell);
                    CardSets.Standard.StormwindHooksCardsGen.OnFireSpellCast(c, spell);
                    CardSets.Standard.TidesCardsGen.OnSpellCast(game, c, spell);
                    CardSets.Standard.ComplexACardsGen.RecordFrostSpell(c, spell);
                    CardSets.Standard.AngstyRhapsodyCardsGen.FireCast(c, spell.Card);
                    if (!c.StartingDeckIds.Contains(spell.Id)) c.SpellsCastOutsideStartingDeck.Add(spell.Card);
                }
			    bool selfRecast = CardSets.Standard.CavernsCardsGen.IsPerpetualFlameRecast(spell);
			    bool twinbow = !cannotCast && !selfRecast &&
				    CardSets.Standard.SunkenCardsGen.ConsumeTwinbow(c);
			    bool therazane = !cannotCast && !selfRecast &&
				    CardSets.Standard.LightOfTheNewMoonCardsGen.ConsumeTherazane(c, spell);
			    int resolvedCasts = 1;
			    if (cannotCast)
			    {
				    c.GraveyardZone.Add(spell);
			    }
			    else if (spell.IsSecret || spell.IsQuest || spell.IsSidequest)
			    {
				    spell.Power?.Trigger?.Activate(spell);
				    c.SecretZone.Add(spell);
				    spell.IsExhausted = true;
			    }
			    else
			    {
				    //spell.Power?.Trigger?.Activate(spell);
				    if (spell.Power?.Trigger != null && spell.ActivatedTrigger == null)
					    spell.Power.Trigger.Activate(spell);
				    // Health-payment effects belong to the hand, before the spell is cast.
				    if (!(spell.Power?.Aura is SabberStoneCore.Auras.AdaptiveEffect payment && payment.IsHealthCost))
					    spell.Power?.Aura?.Activate(spell);

				    QueueSpellPower(c, spell, target, chooseOne);
				    if (additionalTargets.Length > 0)
					    ResolveAdjacentTargets(c, game, spell, additionalTargets, chooseOne);

				    // Stormcaller Bru'kan (SW_031t7e): the spell casts again, on the same target while it is alive
				    // (no replay shows a recast after the target died; it is skipped then).
				    bool existingDouble = !selfRecast && (CardSets.Standard.EmeraldDreamMechanics.SpellsCastTwice(c) ||
                        spell[CardSets.Standard.FabledCardsGen.DoubleSpell] > 0 ||
                        CardSets.Standard.HandAndPlayMechanics.CastsTwice(spell) ||
                        CardSets.Standard.AstralAutomatonCardsGen.CastsTwice(c, spell) ||
                        CardSets.Standard.BreakingOutMechanics.CastsTwice(spell) ||
                        CardSets.Standard.ColossalCardsGen.SinestraDoubles(c, spell) ||
                        CardSets.Standard.SpellCardsGen.VexallusDoubles(c, spell) ||
                        CardSets.Standard.SpecialCardsGen.MalygosDoubles(c, spell) ||
                        (spell[CardSets.Standard.LightOfTheNewMoonCardsGen.ManualSpellInProgress] != 0 &&
                         CardSets.Standard.AnduinsGiftCardsGen.ConsumeTyrande(c)));
				    int repetitions = (existingDouble || twinbow ? 2 : 1) * (therazane ? 2 : 1);
				    for (int i = 1; i < repetitions; i++)
				    {
					    game.ProcessTasks();
					    if (target != null && (target.ToBeDestroyed || target is not Hero && target.Zone?.Type != Zone.PLAY)) break;
					    resolvedCasts++;
					    CardSets.Standard.SunkenCardsGen.RecordHeldSpell(c, spell);
					    CardSets.Standard.SpaceOpeningCardsGen.OnSpellCast(c, spell);
					    CardSets.Standard.StormwindHooksCardsGen.OnFireSpellCast(c, spell);
					    CardSets.Standard.TidesCardsGen.OnSpellCast(game, c, spell);
					    if (!c.StartingDeckIds.Contains(spell.Id)) c.SpellsCastOutsideStartingDeck.Add(spell.Card);
					    QueueSpellPower(c, spell, target, chooseOne);
				    }

				    if (spell.IsTwinSpell)
				    {
					    Card copy = spell.Card[GameTag.TWINSPELL_COPY] > 0
                            ? Cards.FromAssetId(spell.Card[GameTag.TWINSPELL_COPY])
                            : Cards.All.FirstOrDefault(card => card.Id == spell.Card.Id + "ts");
                        if (copy == null || !copy.Implemented)
                            throw new InvalidOperationException("Missing implemented Twinspell copy for " + spell.Card.Id);
                        Entity.FromCard(in c, copy, zone: c.HandZone);
				    }

				    // process power tasks
				    game.ProcessTasks();

					if (!skipOverload)
						OverloadBlock(c, spell, game.History);

				    // An Objective waits in the Secret Zone until its counter runs out.
				    if (spell.IsObjective)
					    CardSets.Standard.ObjectiveMechanics.Settle(c, spell);
				    else
					    c.GraveyardZone.Add(spell);
			    }
			    game.TaskQueue.EndEvent();
			    if (!cannotCast)
			    {
				    CardSets.Standard.RiffCardsGen.RecordResolvedPlay(c, spell);
				    CardSets.Standard.SunkenCardsGen.OnSpellCastResolved(c, resolvedCasts);
				    c[CardSets.Standard.UnderbrushTrackerCardsGen.ResolvedSpells]++;
				    if (spell[CardSets.Standard.LightOfTheNewMoonCardsGen.ManualSpellInProgress] != 0)
					    spell[CardSets.Standard.LightOfTheNewMoonCardsGen.ManualSpellResolutions]++;
				    EventMetaData previousEvent = game.CurrentEventData;
				    game.CurrentEventData = new EventMetaData(spell, target);
				    try
				    {
					    game.TaskQueue.StartEvent();
					    game.TriggerManager.OnSpellCastResolvedTrigger(spell);
					    game.ProcessTasks();
					    game.TaskQueue.EndEvent();
				    }
				    finally { game.CurrentEventData = previousEvent; }
			    }
		    };

	    private static void QueueSpellPower(Controller c, Spell spell, ICharacter target, int chooseOne)
	    {
		    if (spell.Combo && c.IsComboActive)
			    spell.ActivateTask(PowerActivation.COMBO, target);
		    else
			    spell.ActivateTask(PowerActivation.POWER, target, chooseOne);
	    }

	    private static void ResolveAdjacentTargets(Controller c, Game game, Spell spell, Minion[] targets, int chooseOne)
	    {
		    game.ProcessTasks();
		    EventMetaData originalEvent = game.CurrentEventData;
		    int originalTarget = spell.CardTarget;
		    foreach (Minion neighbor in targets)
		    {
			    if (!SpellMechanics.IsLegalAddedTarget(spell, neighbor, chooseOne))
				    continue;
			    game.TaskQueue.StartEvent();
			    game.CurrentEventData = new EventMetaData(spell, neighbor);
			    spell.CardTarget = neighbor.Id;
			    try
			    {
				    QueueSpellPower(c, spell, neighbor, chooseOne);
				    game.ProcessTasks();
			    }
			    finally
			    {
				    spell.CardTarget = originalTarget;
				    game.CurrentEventData = originalEvent;
				    game.TaskQueue.EndEvent();
			    }
		    }
	    }
    }
}
