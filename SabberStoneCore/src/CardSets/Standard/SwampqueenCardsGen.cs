// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
    internal static class SwampqueenCardsGen
    {
        private static bool Targeted(Card spell) => spell.TargetingType != TargetingType.None;

        private static Card[] Offers(Game game, bool untargetedOnly)
        {
            Card[] pool = GoldwingMinionsCardsGen.FormatPool(game)
                .Where(card => card.Type == CardType.SPELL && Cards.IsClassCard(card, CardClass.SHAMAN) &&
                    (!untargetedOnly || !Targeted(card))).ToArray();
            if (pool.Length > 1) game.OnRandomHappened(true);
            return DiscoverTask.GetChoices(new[] { pool }, 3, game.Random);
        }

        private static void GiveHorror(Game game, Controller controller, IEntity source, Card first, Card second)
        {
            Card horror = Cards.FromId("DAL_431t").WithIdentity("DAL_431t/" + first.Id + "/" + second.Id, 52812);
            horror.Text = "Battlecry: Cast " + first.Name + " and " + second.Name + ".";
            Card targeted = Targeted(first) ? first : Targeted(second) ? second : null;
            var requirements = targeted?.PlayRequirements.Where(pair => pair.Key.ToString().Contains("TARGET"))
                .ToDictionary(pair => pair.Key, pair => pair.Value) ?? new Dictionary<PlayReq, int>();
            requirements.Remove(PlayReq.REQ_TARGET_TO_PLAY);
            requirements.Remove(PlayReq.REQ_TARGET_FOR_COMBO);
            if (targeted != null) requirements[PlayReq.REQ_TARGET_IF_AVAILABLE] = 0;
            horror.SetPlayRequirements(requirements);
            horror.Power = new Power
            {
                InfoCardId = "DAL_431t",
                TargetingCondition = targeted?.Power?.TargetingCondition,
                PowerTask = new CustomTask((g, c, s, t, stack) =>
                {
                    foreach (Card definition in new[] { first, second })
                    {
                        ICharacter destination = Targeted(definition) ? t as ICharacter : null;
                        if (Targeted(definition) && destination == null) continue;
                        if (destination is Minion minion && (minion.ToBeDestroyed || minion.Zone?.Type != Zone.PLAY)) continue;
                        var spell = (Spell)Entity.FromCard(c, definition);
                        // The Horror has one Battlecry target; the taught spells keep their order.
                        if (definition.ChooseOne) spell[GameTag.CHOOSE_BOTH] = 1;
                        Generic.CastSpell(c, g, spell, destination, 0);
                    }
                })
            };
            IPlayable entity = Entity.FromCard(controller, horror, new EntityData { { GameTag.DISPLAYED_CREATOR, source.Id } });
            Generic.AddHandPhase(controller, entity);
        }

        internal static void AddAll(IDictionary<string, CardDef> cards)
        {
            cards["DAL_431"] = new CardDef(new Power
            {
                PowerTask = new CustomTask((game, controller, source, target, stack) =>
                {
                    Card[] offers = Offers(game, false);
                    if (offers.Length == 0) return;
                    Generic.CreateChoiceCards(controller, source, null, ChoiceType.GENERAL, ChoiceAction.KEEP, offers,
                        new CustomTask((g, c, s, picked, st) =>
                        {
                            Card first = picked.Card;
                            Card[] second = Offers(g, Targeted(first));
                            if (second.Length == 0) return;
                            // Finish teaching this Horror before a repeated Battlecry's first choice.
                            Choice waiting = c.Choice.NextChoice;
                            c.Choice.NextChoice = null;
                            Generic.CreateChoiceCards(c, s, null, ChoiceType.GENERAL, ChoiceAction.KEEP, second,
                                new CustomTask((gg, cc, ss, selected, stack2) =>
                                    GiveHorror(gg, cc, ss, first, selected.Card)));
                            c.Choice.NextChoice.NextChoice = waiting;
                        }));
                })
            });
            cards["DAL_431t"] = new CardDef();
        }
    }
}
