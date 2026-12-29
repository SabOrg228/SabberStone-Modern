// Hearthstone game data © Blizzard Entertainment. All rights reserved.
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
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using SabberStoneCore.CardSets.Standard;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;

namespace SabberStoneCore.Loader
{
	internal interface ICardLoader
	{
		Card[] Load();
	}

	internal class CardLoader : ICardLoader
	{
		private static Assembly Assembly => typeof(CardLoader).GetTypeInfo().Assembly;

		public Card[] Load()
		{
			// Get XML definitions from assembly embedded resource
			var cardDefsXml =
				XDocument.Load(Assembly.GetManifestResourceStream("SabberStoneCore.Resources.CardDefs.xml"));
			//var cardDefsXml = XDocument.Load(@"");
			//var cardXml = XDocument.Load(Assembly.GetManifestResourceStream("SabberStoneCore.Loader.Data.CARD.xml"));
			// Parse XML
			var cardDefs = (from r in cardDefsXml.Descendants("Entity")
							select new
							{
								Id = r.Attribute("CardID").Value,
								AssetId = r.Attribute("ID").Value,

								// Unfortunately the file contains some duplicate tags
								// so we have to make a list first and weed out the unique ones
								Tags = (from tag in r.Descendants("Tag")
										select new Tag(
											gameTag: (GameTag)Enum.Parse(typeof(GameTag), tag.Attribute("enumID").Value),
											tagValue:
											tag.Attribute("value") != null
												? (TagValue)Int32.Parse(tag.Attribute("value").Value)
												: (tag.Attribute("type").Value == "String"
													? (TagValue)tag.Value
													: (tag.Attribute("type").Value == "LocString"
														? (TagValue)tag.Element("enUS").Value
														: (TagValue)0
													)))).ToArray(),
								Requirements = (from req in r.Descendants("PlayRequirement")
												select new
												{
													Req = (PlayReq)Enum.Parse(typeof(PlayReq), req.Attribute("reqID").Value),
													Param = (req.Attribute("param").Value != "" ? Int32.Parse(req.Attribute("param").Value) : 0)
												}).Distinct() // avoiding duplicate playrequirment unsure if it is intended or not ...
												.ToDictionary(x => x.Req, x => x.Param),
								Entourage = (from ent in r.Descendants("EntourageCard")
											 select ent.Attribute("cardID").Value).ToArray(),
								ReferenzTag = (from rtag in r.Descendants("ReferencedTag")
											   select new Tag(
												   gameTag: (GameTag)Enum.Parse(typeof(GameTag), rtag.Attribute("enumID").Value),
												   tagValue:
												   rtag.Attribute("value") != null
													   ? (TagValue)Int32.Parse(rtag.Attribute("value").Value)
													   : (rtag.Attribute("type").Value == "String"
														   ? (TagValue)rtag.Value
														   : (rtag.Attribute("type").Value == "LocString"
															   ? (TagValue)rtag.Element("enUS").Value
															   : (TagValue)0
														   )))).ToArray()
							}).ToArray();

			// Build card database
			var cards = new Card[cardDefs.Length];
			for(int i = 0; i < cardDefs.Length; i++)
			{
				// Skip PlaceholderCard etc.
				//if (!dbfCards.ContainsKey(card.Id))
				//    continue;
				var card = cardDefs[i];
				cards[i] = new Card(card.Id, Int32.Parse(card.AssetId), card.Tags,
						card.Requirements, card.Entourage, card.ReferenzTag);
			}
			Card[] scholomanceCards = ScholomanceCardsGen.GetCardMetadata();
			Card[] classicNativeCards = ClassicNativeCardsGen.GetCardMetadata();
			Card[] unregisteredCards = UnregisteredCardsGen.GetCardMetadata();
			Card[] deathKnightCards = DeathKnightMetadata.GetCards();
			Card[] outcastCards = OutcastMetadata.GetCards();
			Card[] spellburstCards = SpellburstMetadata.GetCards();
			Card[] multiKeywordCards = MultiKeywordMetadata.GetCards();
			int existingCount = cards.Length;
			Array.Resize(ref cards, existingCount + scholomanceCards.Length + classicNativeCards.Length + unregisteredCards.Length + deathKnightCards.Length + outcastCards.Length + spellburstCards.Length);
			Array.Copy(scholomanceCards, 0, cards, existingCount, scholomanceCards.Length);
			Array.Copy(classicNativeCards, 0, cards, existingCount + scholomanceCards.Length, classicNativeCards.Length);
			Array.Copy(unregisteredCards, 0, cards, existingCount + scholomanceCards.Length + classicNativeCards.Length, unregisteredCards.Length);
			Array.Copy(deathKnightCards, 0, cards, existingCount + scholomanceCards.Length + classicNativeCards.Length + unregisteredCards.Length, deathKnightCards.Length);
			Array.Copy(outcastCards, 0, cards, existingCount + scholomanceCards.Length + classicNativeCards.Length + unregisteredCards.Length + deathKnightCards.Length, outcastCards.Length);
			Array.Copy(spellburstCards, 0, cards, existingCount + scholomanceCards.Length + classicNativeCards.Length + unregisteredCards.Length + deathKnightCards.Length + outcastCards.Length, spellburstCards.Length);
			int keywordStart = cards.Length;
			Array.Resize(ref cards, keywordStart + multiKeywordCards.Length);
			Array.Copy(multiKeywordCards, 0, cards, keywordStart, multiKeywordCards.Length);
			Card[] expansionCards = KeywordExpansionMetadata.GetCards();
			int expansionStart = cards.Length;
			Array.Resize(ref cards, expansionStart + expansionCards.Length);
			Array.Copy(expansionCards, 0, cards, expansionStart, expansionCards.Length);
			Card[] additionalKeywordCards = AdditionalKeywordMetadata.GetCards();
			int additionalKeywordStart = cards.Length;
			Array.Resize(ref cards, additionalKeywordStart + additionalKeywordCards.Length);
			Array.Copy(additionalKeywordCards, 0, cards, additionalKeywordStart, additionalKeywordCards.Length);
			Card[] combatKeywordCards = CombatKeywordMetadata.GetCards();
			int combatKeywordStart = cards.Length;
			Array.Resize(ref cards, combatKeywordStart + combatKeywordCards.Length);
			Array.Copy(combatKeywordCards, 0, cards, combatKeywordStart, combatKeywordCards.Length);
			cards[Array.FindIndex(cards, card => card.Id == "DREAM_01")] = CombatKeywordMetadata.GetLaughingSister();
			int tidalSurgeIndex = Array.FindIndex(cards, card => card.Id == "UNG_817");
			if (tidalSurgeIndex >= 0)
			{
				cards[tidalSurgeIndex] = new Card("UNG_817", 41521,
					new Tag[] {
						new Tag(GameTag.CARDNAME, CardTextCatalog.Get("UNG_817", "CARDNAME", "XML255")),
						new Tag(GameTag.CARDTEXT, "<b>Lifesteal</b>\nDeal $5 damage to a minion."),
						new Tag(GameTag.COST, 3),
						new Tag(GameTag.CARD_SET, 27),
						new Tag(GameTag.CLASS, 8),
						new Tag(GameTag.CARDTYPE, 5),
						new Tag(GameTag.RARITY, 1),
						new Tag(GameTag.COLLECTIBLE, 1),
						new Tag(GameTag.LIFESTEAL, 1)
					},
					new Dictionary<PlayReq, int> { { PlayReq.REQ_TARGET_TO_PLAY, 0 }, { PlayReq.REQ_MINION_TARGET, 0 } },
					new string[0],
					new Tag[0]);
			}
			Card[] foundationCards = FiveKeywordMetadata.GetCards();
			int foundationStart = cards.Length;
			Array.Resize(ref cards, foundationStart + foundationCards.Length);
			Array.Copy(foundationCards, 0, cards, foundationStart, foundationCards.Length);
			Card[] fixedSummonsCards = FixedSummonsMetadata.GetCards();
			int fixedSummonsStart = cards.Length;
			Array.Resize(ref cards, fixedSummonsStart + fixedSummonsCards.Length);
			Array.Copy(fixedSummonsCards, 0, cards, fixedSummonsStart, fixedSummonsCards.Length);
			Card[] deterministicDeathrattlesCards = DeterministicDeathrattlesMetadata.GetCards();
			int deterministicDeathrattlesStart = cards.Length;
			Array.Resize(ref cards, deterministicDeathrattlesStart + deterministicDeathrattlesCards.Length);
			Array.Copy(deterministicDeathrattlesCards, 0, cards, deterministicDeathrattlesStart, deterministicDeathrattlesCards.Length);
			Card[] simpleEffectsCards = SimpleEffectsMetadata.GetCards();
			int simpleEffectsStart = cards.Length;
			Array.Resize(ref cards, simpleEffectsStart + simpleEffectsCards.Length);
			Array.Copy(simpleEffectsCards, 0, cards, simpleEffectsStart, simpleEffectsCards.Length);
			Card[] conditionalBattlecriesCards = ConditionalBattlecriesMetadata.GetCards();
			int conditionalBattlecriesStart = cards.Length;
			Array.Resize(ref cards, conditionalBattlecriesStart + conditionalBattlecriesCards.Length);
			Array.Copy(conditionalBattlecriesCards, 0, cards, conditionalBattlecriesStart, conditionalBattlecriesCards.Length);
			Card[] weaponsLocationsCards = WeaponsLocationsMetadata.GetCards();
			int weaponsLocationsStart = cards.Length;
			Array.Resize(ref cards, weaponsLocationsStart + weaponsLocationsCards.Length);
			Array.Copy(weaponsLocationsCards, 0, cards, weaponsLocationsStart, weaponsLocationsCards.Length);
			Card[] discoverPoolsCards = DiscoverPoolsMetadata.GetCards();
			int discoverPoolsStart = cards.Length;
			Array.Resize(ref cards, discoverPoolsStart + discoverPoolsCards.Length);
			Array.Copy(discoverPoolsCards, 0, cards, discoverPoolsStart, discoverPoolsCards.Length);
			Card[] copyTransformCards = CopyTransformMetadata.GetCards();
			int copyTransformStart = cards.Length;
			Array.Resize(ref cards, copyTransformStart + copyTransformCards.Length);
			Array.Copy(copyTransformCards, 0, cards, copyTransformStart, copyTransformCards.Length);
			Card[] randomPoolCards = RandomPoolMetadata.GetCards();
					int randomPoolStart = cards.Length;
					Array.Resize(ref cards, randomPoolStart + randomPoolCards.Length);
					Array.Copy(randomPoolCards, 0, cards, randomPoolStart, randomPoolCards.Length);
			Card[] countersThresholdsCards = CountersThresholdsMetadata.GetCards();
			int countersThresholdsStart = cards.Length;
			Array.Resize(ref cards, countersThresholdsStart + countersThresholdsCards.Length);
			Array.Copy(countersThresholdsCards, 0, cards, countersThresholdsStart, countersThresholdsCards.Length);
			Card[] persistentAurasCards = PersistentAurasMetadata.GetCards();
			int persistentAurasStart = cards.Length;
			Array.Resize(ref cards, persistentAurasStart + persistentAurasCards.Length);
			Array.Copy(persistentAurasCards, 0, cards, persistentAurasStart, persistentAurasCards.Length);
			Card[] secretsCards = SecretsMetadata.GetCards();
			int secretsStart = cards.Length;
			Array.Resize(ref cards, secretsStart + secretsCards.Length);
			Array.Copy(secretsCards, 0, cards, secretsStart, secretsCards.Length);
			Card[] reprintsCards = ReprintsMetadata.GetCards();
			int reprintsStart = cards.Length;
			Array.Resize(ref cards, reprintsStart + reprintsCards.Length);
			Array.Copy(reprintsCards, 0, cards, reprintsStart, reprintsCards.Length);
			Card[] aldrachiWarbladesOutcastCards = AldrachiWarbladesOutcastMetadata.GetCards();
			int aldrachiWarbladesOutcastStart = cards.Length;
			Array.Resize(ref cards, aldrachiWarbladesOutcastStart + aldrachiWarbladesOutcastCards.Length);
			Array.Copy(aldrachiWarbladesOutcastCards, 0, cards, aldrachiWarbladesOutcastStart, aldrachiWarbladesOutcastCards.Length);
			Card[] driftVanillaCards = DriftVanillaMetadata.GetCards();
			int driftVanillaStart = cards.Length;
			Array.Resize(ref cards, driftVanillaStart + driftVanillaCards.Length);
			Array.Copy(driftVanillaCards, 0, cards, driftVanillaStart, driftVanillaCards.Length);
			Card[] primeCards = PrimeMetadata.GetCards();
			int primeStart = cards.Length;
			Array.Resize(ref cards, primeStart + primeCards.Length);
			Array.Copy(primeCards, 0, cards, primeStart, primeCards.Length);
			Card[] shieldShatterCards = ShieldShatterMetadata.GetCards();
			int shieldShatterStart = cards.Length;
			Array.Resize(ref cards, shieldShatterStart + shieldShatterCards.Length);
			Array.Copy(shieldShatterCards, 0, cards, shieldShatterStart, shieldShatterCards.Length);
			Card[] sacrificialSummonerCards = SacrificialSummonerMetadata.GetCards();
			int sacrificialSummonerStart = cards.Length;
			Array.Resize(ref cards, sacrificialSummonerStart + sacrificialSummonerCards.Length);
			Array.Copy(sacrificialSummonerCards, 0, cards, sacrificialSummonerStart, sacrificialSummonerCards.Length);
			Card[] frozenBucklerCards = FrozenBucklerMetadata.GetCards();
			int frozenBucklerStart = cards.Length;
			Array.Resize(ref cards, frozenBucklerStart + frozenBucklerCards.Length);
			Array.Copy(frozenBucklerCards, 0, cards, frozenBucklerStart, frozenBucklerCards.Length);
			Card[] evocationCards = EvocationMetadata.GetCards();
			int evocationStart = cards.Length;
			Array.Resize(ref cards, evocationStart + evocationCards.Length);
			Array.Copy(evocationCards, 0, cards, evocationStart, evocationCards.Length);
			Card[] wantedPosterCards = WantedPosterMetadata.GetCards();
			int wantedPosterStart = cards.Length;
			Array.Resize(ref cards, wantedPosterStart + wantedPosterCards.Length);
			Array.Copy(wantedPosterCards, 0, cards, wantedPosterStart, wantedPosterCards.Length);
			Card[] cThunTheShatteredCards = CThunTheShatteredMetadata.GetCards();
			int cThunTheShatteredStart = cards.Length;
			Array.Resize(ref cards, cThunTheShatteredStart + cThunTheShatteredCards.Length);
			Array.Copy(cThunTheShatteredCards, 0, cards, cThunTheShatteredStart, cThunTheShatteredCards.Length);
			Card[] rubySanctumCards = RubySanctumMetadata.GetCards();
			int rubySanctumStart = cards.Length;
			Array.Resize(ref cards, rubySanctumStart + rubySanctumCards.Length);
			Array.Copy(rubySanctumCards, 0, cards, rubySanctumStart, rubySanctumCards.Length);
			Card[] photographerFizzleCards = PhotographerFizzleMetadata.GetCards();
			int photographerFizzleStart = cards.Length;
			Array.Resize(ref cards, photographerFizzleStart + photographerFizzleCards.Length);
			Array.Copy(photographerFizzleCards, 0, cards, photographerFizzleStart, photographerFizzleCards.Length);
			Card[] sI7SupplierCards = SI7SupplierMetadata.GetCards();
			int sI7SupplierStart = cards.Length;
			Array.Resize(ref cards, sI7SupplierStart + sI7SupplierCards.Length);
			Array.Copy(sI7SupplierCards, 0, cards, sI7SupplierStart, sI7SupplierCards.Length);
			Card[] trickySatyrCards = TrickySatyrMetadata.GetCards();
			int trickySatyrStart = cards.Length;
			Array.Resize(ref cards, trickySatyrStart + trickySatyrCards.Length);
			Array.Copy(trickySatyrCards, 0, cards, trickySatyrStart, trickySatyrCards.Length);
			var before71 = new HashSet<string>(cards.Select(c => c.Id));
			Card[] coreCards = CoreMetadata.GetCards().Concat(FabledCardsGen.ObjectiveCards())
				.Concat(new[] { EffectsCardsGen.AuraObjective() })
				.Concat(CraftHandMetadata.GetCards()).Concat(EffectsMetadata.GetCards())
				.Concat(ZephrysMetadata.GetCards())
				.Where(c => !before71.Contains(c.Id)).GroupBy(c => c.Id).Select(g => g.Last()).ToArray();
			int coreStart = cards.Length;
			Array.Resize(ref cards, coreStart + coreCards.Length);
			Array.Copy(coreCards, 0, cards, coreStart, coreCards.Length);
			Card[] oldGodCards = OldGodMetadata.GetCards().Concat(AssembleMetadata.GetCards()).ToArray();
			int oldGodStart = cards.Length;
			Array.Resize(ref cards, oldGodStart + oldGodCards.Length);
			Array.Copy(oldGodCards, 0, cards, oldGodStart, oldGodCards.Length);
			Card[] snowfallGuardianCards = SnowfallGuardianMetadata.GetCards();
			int snowfallGuardianStart = cards.Length;
			Array.Resize(ref cards, snowfallGuardianStart + snowfallGuardianCards.Length);
			Array.Copy(snowfallGuardianCards, 0, cards, snowfallGuardianStart, snowfallGuardianCards.Length);
			Card[] spammyArcanistCards = SpammyArcanistMetadata.GetCards();
			int spammyArcanistStart = cards.Length;
			Array.Resize(ref cards, spammyArcanistStart + spammyArcanistCards.Length);
			Array.Copy(spammyArcanistCards, 0, cards, spammyArcanistStart, spammyArcanistCards.Length);
			Card[] toTheFrontCards = ToTheFrontMetadata.GetCards();
			int toTheFrontStart = cards.Length;
			Array.Resize(ref cards, toTheFrontStart + toTheFrontCards.Length);
			Array.Copy(toTheFrontCards, 0, cards, toTheFrontStart, toTheFrontCards.Length);
			Card[] snowblindHarpyCards = SnowblindHarpyMetadata.GetCards();
			int snowblindHarpyStart = cards.Length;
			Array.Resize(ref cards, snowblindHarpyStart + snowblindHarpyCards.Length);
			Array.Copy(snowblindHarpyCards, 0, cards, snowblindHarpyStart, snowblindHarpyCards.Length);
			Card[] graveDefilerCards = GraveDefilerMetadata.GetCards();
			int graveDefilerStart = cards.Length;
			Array.Resize(ref cards, graveDefilerStart + graveDefilerCards.Length);
			Array.Copy(graveDefilerCards, 0, cards, graveDefilerStart, graveDefilerCards.Length);
			Card[] doubleAgentCards = DoubleAgentMetadata.GetCards();
			int doubleAgentStart = cards.Length;
			Array.Resize(ref cards, doubleAgentStart + doubleAgentCards.Length);
			Array.Copy(doubleAgentCards, 0, cards, doubleAgentStart, doubleAgentCards.Length);
			Card[] frozenStagguardCards = FrozenStagguardMetadata.GetCards().Concat(DurationCardsGen.ObjectiveCards()).ToArray();
			int frozenStagguardStart = cards.Length;
			Array.Resize(ref cards, frozenStagguardStart + frozenStagguardCards.Length);
			Array.Copy(frozenStagguardCards, 0, cards, frozenStagguardStart, frozenStagguardCards.Length);
			Card[] fullBlownEvilCards = FullBlownEvilMetadata.GetCards();
			int fullBlownEvilStart = cards.Length;
			Array.Resize(ref cards, fullBlownEvilStart + fullBlownEvilCards.Length);
			Array.Copy(fullBlownEvilCards, 0, cards, fullBlownEvilStart, fullBlownEvilCards.Length);
			Card[] flurryRank1Cards = FlurryRank1Metadata.GetCards();
			int flurryRank1Start = cards.Length;
			Array.Resize(ref cards, flurryRank1Start + flurryRank1Cards.Length);
			Array.Copy(flurryRank1Cards, 0, cards, flurryRank1Start, flurryRank1Cards.Length);
			Card[] scholomancePoolsCards = ScholomancePoolsMetadata.GetCards();
			int scholomancePoolsStart = cards.Length;
			Array.Resize(ref cards, scholomancePoolsStart + scholomancePoolsCards.Length);
			Array.Copy(scholomancePoolsCards, 0, cards, scholomancePoolsStart, scholomancePoolsCards.Length);
			Card[] lightcallerCards = LightcallerMetadata.GetCards().Concat(SimpleCardsGen.ObjectiveCards())
				.Concat(RitualCardsGen.ObjectiveCards())
				.Concat(BeCardsGen.ObjectiveCards()).ToArray();
			int lightcallerStart = cards.Length;
			Array.Resize(ref cards, lightcallerStart + lightcallerCards.Length);
			Array.Copy(lightcallerCards, 0, cards, lightcallerStart, lightcallerCards.Length);
			Card[] escapefromVioletHoldCards = EscapefromVioletHoldMetadata.GetCards();
			int escapefromVioletHoldStart = cards.Length;
			Array.Resize(ref cards, escapefromVioletHoldStart + escapefromVioletHoldCards.Length);
			Array.Copy(escapefromVioletHoldCards, 0, cards, escapefromVioletHoldStart, escapefromVioletHoldCards.Length);
			Card[] shadowHunterVoljinCards = ShadowHunterVoljinMetadata.GetCards();
			int shadowHunterVoljinStart = cards.Length;
			Array.Resize(ref cards, shadowHunterVoljinStart + shadowHunterVoljinCards.Length);
			Array.Copy(shadowHunterVoljinCards, 0, cards, shadowHunterVoljinStart, shadowHunterVoljinCards.Length);
			var before87 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] facelessReplicatorCards = FacelessReplicatorMetadata.GetCards().Concat(FacelessReplicatorCardsGen.ObjectiveCards())
				.Where(card => !before87.Contains(card.Id)).ToArray();
			int facelessReplicatorStart = cards.Length;
			Array.Resize(ref cards, facelessReplicatorStart + facelessReplicatorCards.Length);
			Array.Copy(facelessReplicatorCards, 0, cards, facelessReplicatorStart, facelessReplicatorCards.Length);
			foreach (Card colossal in facelessReplicatorCards)
				if (colossal.Id == "CATA_550")
					colossal.ColossalAppendages.AddRange(CataclysmSpecialCardsGen.MagmawBodies);
				else if (colossal.Id == "CATA_432")
					colossal.ColossalAppendages.AddRange(new[] { "CATA_432t1", "CATA_432t2", "CATA_432t3", "CATA_432t4" });
			var before88 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] holdTheBridgeCards = HoldTheBridgeMetadata.GetCards().Where(card => !before88.Contains(card.Id)).ToArray();
			int holdTheBridgeStart = cards.Length;
			Array.Resize(ref cards, holdTheBridgeStart + holdTheBridgeCards.Length);
			Array.Copy(holdTheBridgeCards, 0, cards, holdTheBridgeStart, holdTheBridgeCards.Length);
			var before89 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] najakHexxenCards = NajakHexxenMetadata.GetCards().Where(card => !before89.Contains(card.Id)).ToArray();
			int najakHexxenStart = cards.Length;
			Array.Resize(ref cards, najakHexxenStart + najakHexxenCards.Length);
			Array.Copy(najakHexxenCards, 0, cards, najakHexxenStart, najakHexxenCards.Length);
			var before90 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] deckHandAndBoardCards = DeckHandAndBoardMetadata.GetCards().Where(card => !before90.Contains(card.Id)).ToArray();
			int deckHandAndBoardStart = cards.Length;
			Array.Resize(ref cards, deckHandAndBoardStart + deckHandAndBoardCards.Length);
			Array.Copy(deckHandAndBoardCards, 0, cards, deckHandAndBoardStart, deckHandAndBoardCards.Length);
			var before91 = new HashSet<string>(cards.Select(card => card.Id));
			// deferred cards are not loaded: without a CardDef they would reach random pools as vanilla minions.
			// TLC_632t2 / TTN_717t1 are server forms the implementation does not use (uses are counted by a tag).
			var deferred91 = new HashSet<string> { "TLC_632t2", "TTN_717t1" };
			Card[] amplifiedSnowflurryCards = AmplifiedSnowflurryMetadata.GetCards()
				.Where(card => !before91.Contains(card.Id) && !deferred91.Contains(card.Id)).ToArray();
			int amplifiedSnowflurryStart = cards.Length;
			Array.Resize(ref cards, amplifiedSnowflurryStart + amplifiedSnowflurryCards.Length);
			Array.Copy(amplifiedSnowflurryCards, 0, cards, amplifiedSnowflurryStart, amplifiedSnowflurryCards.Length);
			var before93 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] bashanaRunetotemCards = BashanaRunetotemMetadata.GetCards().Where(card => !before93.Contains(card.Id)).ToArray();
			int bashanaRunetotemStart = cards.Length;
			Array.Resize(ref cards, bashanaRunetotemStart + bashanaRunetotemCards.Length);
			Array.Copy(bashanaRunetotemCards, 0, cards, bashanaRunetotemStart, bashanaRunetotemCards.Length);
			var before95 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] maestraMaskMerchantCards = MaestraMaskMerchantMetadata.GetCards().Where(card => !before95.Contains(card.Id)).ToArray();
			int maestraMaskMerchantStart = cards.Length;
			Array.Resize(ref cards, maestraMaskMerchantStart + maestraMaskMerchantCards.Length);
			Array.Copy(maestraMaskMerchantCards, 0, cards, maestraMaskMerchantStart, maestraMaskMerchantCards.Length);
			var before96 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] emeraldDreamCards = EmeraldDreamMetadata.GetCards().Where(card => !before96.Contains(card.Id)).ToArray();
			int emeraldDreamStart = cards.Length;
			Array.Resize(ref cards, emeraldDreamStart + emeraldDreamCards.Length);
			Array.Copy(emeraldDreamCards, 0, cards, emeraldDreamStart, emeraldDreamCards.Length);
			var before97 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] inspiringMaulCards = InspiringMaulMetadata.GetCards().Where(card => !before97.Contains(card.Id)).ToArray();
			int inspiringMaulStart = cards.Length;
			Array.Resize(ref cards, inspiringMaulStart + inspiringMaulCards.Length);
			Array.Copy(inspiringMaulCards, 0, cards, inspiringMaulStart, inspiringMaulCards.Length);
			var before98 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] humongousOwlCards = HumongousOwlMetadata.GetCards().Where(card => !before98.Contains(card.Id)).ToArray();
			int humongousOwlStart = cards.Length;
			Array.Resize(ref cards, humongousOwlStart + humongousOwlCards.Length);
			Array.Copy(humongousOwlCards, 0, cards, humongousOwlStart, humongousOwlCards.Length);
			var before99 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] dragonSoulShatteredCards = DragonSoulShatteredMetadata.GetCards().Where(card => !before99.Contains(card.Id)).ToArray();
			int dragonSoulShatteredStart = cards.Length;
			Array.Resize(ref cards, dragonSoulShatteredStart + dragonSoulShatteredCards.Length);
			Array.Copy(dragonSoulShatteredCards, 0, cards, dragonSoulShatteredStart, dragonSoulShatteredCards.Length);
			var before100 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] godfatherKazakusCards = GodfatherKazakusMetadata.GetCards().Concat(GodfatherKazakusCardsGen.ObjectiveCards())
				.Where(card => !before100.Contains(card.Id)).ToArray();
			int godfatherKazakusStart = cards.Length;
			Array.Resize(ref cards, godfatherKazakusStart + godfatherKazakusCards.Length);
			Array.Copy(godfatherKazakusCards, 0, cards, godfatherKazakusStart, godfatherKazakusCards.Length);
			var before101A = new HashSet<string>(cards.Select(card => card.Id));
			Card[] beCards = BeMetadata.GetCards()
				.Where(card => !before101A.Contains(card.Id)).ToArray();
			int beStart = cards.Length;
			Array.Resize(ref cards, beStart + beCards.Length);
			Array.Copy(beCards, 0, cards, beStart, beCards.Length);
			var before101B = new HashSet<string>(cards.Select(card => card.Id));
			Card[] tamsinsPhylacteryCards = TamsinsPhylacteryMetadata.GetCards()
				.Where(card => !before101B.Contains(card.Id)).ToArray();
			int tamsinsPhylacteryStart = cards.Length;
			Array.Resize(ref cards, tamsinsPhylacteryStart + tamsinsPhylacteryCards.Length);
			Array.Copy(tamsinsPhylacteryCards, 0, cards, tamsinsPhylacteryStart, tamsinsPhylacteryCards.Length);
			var before101C = new HashSet<string>(cards.Select(card => card.Id));
			Card[] gallopingSaviorCards = GallopingSaviorMetadata.GetCards()
				.Where(card => !before101C.Contains(card.Id)).ToArray();
			int gallopingSaviorStart = cards.Length;
			Array.Resize(ref cards, gallopingSaviorStart + gallopingSaviorCards.Length);
			Array.Copy(gallopingSaviorCards, 0, cards, gallopingSaviorStart, gallopingSaviorCards.Length);
			var before101D = new HashSet<string>(cards.Select(card => card.Id));
			Card[] timeTravelCards = TimeTravelMetadata.GetCards()
				.Where(card => !before101D.Contains(card.Id)).ToArray();
			int timeTravelStart = cards.Length;
			Array.Resize(ref cards, timeTravelStart + timeTravelCards.Length);
			Array.Copy(timeTravelCards, 0, cards, timeTravelStart, timeTravelCards.Length);
			var before101E = new HashSet<string>(cards.Select(card => card.Id));
			Card[] chaosStrikeCards = ChaosStrikeMetadata.GetCards()
				.Where(card => !before101E.Contains(card.Id)).ToArray();
			int chaosStrikeStart = cards.Length;
			Array.Resize(ref cards, chaosStrikeStart + chaosStrikeCards.Length);
			Array.Copy(chaosStrikeCards, 0, cards, chaosStrikeStart, chaosStrikeCards.Length);
			var before101F = new HashSet<string>(cards.Select(card => card.Id));
			Card[] gelbinsTriumphCards = GelbinsTriumphMetadata.GetCards()
				.Where(card => !before101F.Contains(card.Id)).ToArray();
			int gelbinsTriumphStart = cards.Length;
			Array.Resize(ref cards, gelbinsTriumphStart + gelbinsTriumphCards.Length);
			Array.Copy(gelbinsTriumphCards, 0, cards, gelbinsTriumphStart, gelbinsTriumphCards.Length);
			var before101G = new HashSet<string>(cards.Select(card => card.Id));
			Card[] massPolymorphCards = MassPolymorphMetadata.GetCards()
				.Where(card => !before101G.Contains(card.Id)).ToArray();
			int massPolymorphStart = cards.Length;
			Array.Resize(ref cards, massPolymorphStart + massPolymorphCards.Length);
			Array.Copy(massPolymorphCards, 0, cards, massPolymorphStart, massPolymorphCards.Length);
			var before101H = new HashSet<string>(cards.Select(card => card.Id));
			Card[] supplyRunCards = SupplyRunMetadata.GetCards().Concat(BrickByBrickCardsGen.ObjectiveCards())
				.Where(card => !before101H.Contains(card.Id)).ToArray();
			int supplyRunStart = cards.Length;
			Array.Resize(ref cards, supplyRunStart + supplyRunCards.Length);
			Array.Copy(supplyRunCards, 0, cards, supplyRunStart, supplyRunCards.Length);
			var before102 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] rajhCards = RajhMetadata.GetCards()
				.Where(card => !before102.Contains(card.Id)).ToArray();
			int rajhStart = cards.Length;
			Array.Resize(ref cards, rajhStart + rajhCards.Length);
			Array.Copy(rajhCards, 0, cards, rajhStart, rajhCards.Length);
			var before103 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] popsicoolerCards = PopsicoolerMetadata.GetCards()
				.Where(card => !before103.Contains(card.Id)).ToArray();
			int popsicoolerStart = cards.Length;
			Array.Resize(ref cards, popsicoolerStart + popsicoolerCards.Length);
			Array.Copy(popsicoolerCards, 0, cards, popsicoolerStart, popsicoolerCards.Length);
			var before104 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] quarantineCards = QuarantineMetadata.GetCards()
				.Concat(PoolsMetadata.GetCards())
				.Concat(HeraldMetadata.GetCards())
				.Concat(AnomaliesMetadata.GetCards())
				.Concat(CreationMetadata.GetCards())
				.Concat(CeaselessMetadata.GetCards())
				.Concat(TreasuresMetadata.GetCards())
				.Concat(TechDependenciesMetadata.GetCards())
				.Concat(SelectorsMetadata.GetCards())
				.Where(card => !before104.Contains(card.Id)).ToArray();
			int quarantineStart = cards.Length;
			Array.Resize(ref cards, quarantineStart + quarantineCards.Length);
			Array.Copy(quarantineCards, 0, cards, quarantineStart, quarantineCards.Length);
			var before105 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] additionalCards105 = IcebloodTowerMetadata.GetCards()
				.Concat(SatyrOverseerMetadata.GetCards())
				.Concat(DunBaldarBunkerMetadata.GetCards())
				.Where(card => !before105.Contains(card.Id)).ToArray();
			int additionalStart105 = cards.Length;
			Array.Resize(ref cards, additionalStart105 + additionalCards105.Length);
			Array.Copy(additionalCards105, 0, cards, additionalStart105, additionalCards105.Length);
			var known106 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] additionalCards106 = SwordEaterMetadata.GetCards()
				.Where(card => !known106.Contains(card.Id)).ToArray();
			// The card text specifies a Deathrattle; the snapshot omits its keyword tag.
			foreach (Card card in additionalCards106.Where(card => card.Id == "REV_319"))
			{
				card.Tags[GameTag.DEATHRATTLE] = 1;
				card.Deathrattle = true;
			}
			int additionalStart106 = cards.Length;
			Array.Resize(ref cards, additionalStart106 + additionalCards106.Length);
			Array.Copy(additionalCards106, 0, cards, additionalStart106, additionalCards106.Length);
			var known107 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] additionalCards107 = EndangeredDodoMetadata.GetCards()
				.Where(card => !known107.Contains(card.Id)).ToArray();
			int additionalStart107 = cards.Length;
			Array.Resize(ref cards, additionalStart107 + additionalCards107.Length);
			Array.Copy(additionalCards107, 0, cards, additionalStart107, additionalCards107.Length);
			var known108 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] additionalCards108 = AlteracValleyMetadata.GetCards()
				.Concat(BarakKodobaneMetadata.GetCards())
				.Concat(ChaoticTendrilCardsGen.AdditionalCards())
				.Where(card => !known108.Contains(card.Id)).ToArray();
			int additionalStart108 = cards.Length;
			Array.Resize(ref cards, additionalStart108 + additionalCards108.Length);
			Array.Copy(additionalCards108, 0, cards, additionalStart108, additionalCards108.Length);
			var known109 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] additionalCards109 = WealthRedistributorMetadata.GetCards()
				.Where(card => !known109.Contains(card.Id)).ToArray();
			int additionalStart109 = cards.Length;
			Array.Resize(ref cards, additionalStart109 + additionalCards109.Length);
			Array.Copy(additionalCards109, 0, cards, additionalStart109, additionalCards109.Length);
			var knownCards = new HashSet<string>(cards.Select(card => card.Id));
			Card[] additionalCards = InzahMetadata.GetCards()
				.Where(card => !knownCards.Contains(card.Id)).ToArray();
			int additionalStart = cards.Length;
			Array.Resize(ref cards, additionalStart + additionalCards.Length);
			Array.Copy(additionalCards, 0, cards, additionalStart, additionalCards.Length);
			var known111 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] additional111 = AirSupportMetadata.GetCards().Where(card => !known111.Contains(card.Id)).ToArray();
			int start111 = cards.Length;
			Array.Resize(ref cards, start111 + additional111.Length);
			Array.Copy(additional111, 0, cards, start111, additional111.Length);
			var known112 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] additional112 = SeascoutOperatorMetadata.GetCards().Where(card => !known112.Contains(card.Id)).ToArray();
			int start112 = cards.Length;
			Array.Resize(ref cards, start112 + additional112.Length);
			Array.Copy(additional112, 0, cards, start112, additional112.Length);
			var known113 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] additional113 = MechanizedMagmaMetadata.GetCards().Where(card => !known113.Contains(card.Id)).ToArray();
			int start113 = cards.Length;
			Array.Resize(ref cards, start113 + additional113.Length);
			Array.Copy(additional113, 0, cards, start113, additional113.Length);
			var known114 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] additional114 = RemorniaLivingBladeMetadata.GetCards().Where(card => !known114.Contains(card.Id)).ToArray();
			int start114 = cards.Length;
			Array.Resize(ref cards, start114 + additional114.Length);
			Array.Copy(additional114, 0, cards, start114, additional114.Length);
			var knownWhizbang = new HashSet<string>(cards.Select(card => card.Id));
			Card[] additionalWhizbang = WhizbangMetadata.GetCards().Where(card => !knownWhizbang.Contains(card.Id)).ToArray();
			int startWhizbang = cards.Length;
			Array.Resize(ref cards, startWhizbang + additionalWhizbang.Length);
			Array.Copy(additionalWhizbang, 0, cards, startWhizbang, additionalWhizbang.Length);
			var known115 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] additional115 = KorrakTheBloodragerMetadata.GetCards().Where(card => !known115.Contains(card.Id)).ToArray();
			int start115 = cards.Length;
			Array.Resize(ref cards, start115 + additional115.Length);
			Array.Copy(additional115, 0, cards, start115, additional115.Length);
			var known116 = new HashSet<string>(cards.Select(card => card.Id));
			Card[] additional116 = ComplexAMetadata.GetCards()
				.Concat(ComplexBMetadata.GetCards())
				.Concat(ComplexCMetadata.GetCards())
				.Concat(AlteracMetadata.GetCards())
				.Concat(ZilliaxMetadata.GetCards())
				.Concat(DeckRewardsMetadata.GetCards())
				.Where(card => known116.Add(card.Id)).ToArray();
			int start116 = cards.Length;
			Array.Resize(ref cards, start116 + additional116.Length);
			Array.Copy(additional116, 0, cards, start116, additional116.Length);
			foreach (Card colossal in amplifiedSnowflurryCards)
			{
				if (ColossalCardsGen.Limbs.TryGetValue(colossal.Id, out string[] limbs91))
					colossal.ColossalAppendages.AddRange(limbs91);
				// a one-turn enchantment on the Controller breaks Game.MainCleanUp; Construct Pylons removes its
				// controller enchantment itself at the end of the turn.
				if (colossal.Id == "SC_755e2")
					colossal.Tags.Remove(GameTag.TAG_ONE_TURN_EFFECT);
			}
			foreach (Card colossal in shadowHunterVoljinCards)
			{
				if (CataclysmMechanics.Limbs.TryGetValue(colossal.Id, out string[] limbs))
					colossal.ColossalAppendages.AddRange(limbs);
				if (colossal.Id == "CATA_153t1")   // replay: the first Charged Hand stands left of Al'Akir
					colossal.ColossalLimbOnLeft = true;
			}

			// Apply the build 251952 stats over the build 38377 XML before loading
			// card definitions. Rebuilding the cards later would discard configured
			// data such as the second race of UNG_084. The source XML stays unchanged.
			// The table also carries keywords, Overload, quest totals and Spell Damage
			// (the manual UNG_852 Taunt and CFM_039 Spell Damage now come from it), and the
			// 251952 text of cards whose effect was aligned to 251952.
			// 2026-10-21: the table is generated from snapshot 255130 (same stats and tags as 251952).
			var knownWild = new HashSet<string>(cards.Select(card => card.Id));
			cards = cards.Concat(RamTamerMetadata.GetCards().Concat(SpellMetadata.GetCards())
				.Concat(AuraMetadata.GetCards())
				.Concat(SpecialMetadata.GetCards())
				.Concat(RecipeMetadata.GetCards())
				.Concat(QueueMetadata.GetCards())
				.Concat(GolemMetadata.GetCards())
				.Concat(GloryChaserMetadata.GetCards())
				.Concat(BarrensMetadata.GetCards())
				.Concat(OutlandAMetadata.GetCards())
				.Concat(OutlandBMetadata.GetCards())
				.Concat(StormwindMetadata.GetCards())
				.Concat(DarkmoonAMetadata.GetCards())
				.Concat(DarkmoonBMetadata.GetCards())
				.Concat(BattleOfTheBandsMetadata.GetCards())
				.Concat(FestivalAMetadata.GetCards())
				.Concat(WildBMetadata.GetCards())
				.Concat(SpaceMetadata.GetCards())
				.Concat(BandsMetadata.GetCards())
				.Concat(LegacyMetadata.GetCards())
				.Concat(ReplayMetadata.GetCards())
				.Concat(RoshamboMetadata.GetCards())
				.Concat(DetailedNotesMetadata.GetCards())
				.Concat(WhizbangsWorkshopWhizbangMetadata.GetCards())
				.Concat(LateMetadata.GetCards())
				.Concat(LichMiniMetadata.GetCards())
				.Concat(OpeningMetadata.GetCards())
				.Concat(TransferStudentMetadata.GetCards())
				.Concat(ScholoMetadata.GetCards())
				.Concat(SpiritJailerMetadata.GetCards())
				.Concat(SpaceSpaceMetadata.GetCards())
				.Concat(ScholomanceScholoMetadata.GetCards())
				.Concat(SpaceOpeningMetadata.GetCards())
				.Concat(StormwindSpecialMetadata.GetCards())
				.Concat(QuestSpecialMetadata.GetCards())
				.Concat(StormwindHooksMetadata.GetCards())
				.Concat(TidesSupportMetadata.GetCards())
				.Concat(StormwindStormwindMetadata.GetCards())
				.Concat(TidesMetadata.GetCards())
				.Concat(ToyMetadata.GetCards())
				.Concat(TlcMetadata.GetCards())
				.Concat(TimeMetadata.GetCards())
				.Concat(PerilsCavernsMetadata.GetCards())
				.Concat(SunkenMetadata.GetCards())
				.Concat(TitansMetadata.GetCards())
				.Concat(WondersMetadata.GetCards())
				.Concat(WorkshopMetadata.GetCards())
				.Concat(YearEndMetadata.GetCards())
				.Concat(YearEndClosingMetadata.GetCards())
				.Concat(DarkmoonRacesMetadata.GetCards())
				.Concat(GalakrondAwakeningMetadata.GetCards())
				.Concat(BadlandsMetadata.GetCards())
				.Concat(HeroMetadata.GetCards())
				.Concat(LichMetadata.GetCards())
				.Concat(RevMetadata.GetCards())
				.Where(card => knownWild.Add(card.Id))).ToArray();

			Dictionary<string, Dictionary<GameTag, int>> snapshotFixes = SnapshotStats.Get();
			snapshotFixes["BE_171"] = new Dictionary<GameTag, int> { [GameTag.TAUNT] = 1 };
			snapshotFixes["MEND_303"] = new Dictionary<GameTag, int> { [GameTag.TAUNT] = 1 };
			snapshotFixes["UNG_067"] = new Dictionary<GameTag, int> { [GameTag.QUEST_PROGRESS_TOTAL] = 4 };
			// Luekk's text specifies +2; the snapshot's SPELLPOWER=1 is a keyword flag.
			snapshotFixes["DEEP_002t2"] = new Dictionary<GameTag, int> { [GameTag.SPELLPOWER] = 2 };
			// Aegwynn's text also specifies +2.
			snapshotFixes["LEG_CS3_001"] = new Dictionary<GameTag, int> { [GameTag.SPELLPOWER] = 2 };
			snapshotFixes["TOY_807"] = new Dictionary<GameTag, int> { [GameTag.SPELLPOWER] = 1 };
			Dictionary<string, string> snapshotTexts = SnapshotStats.Texts();
			snapshotFixes["WON_092he"] = new Dictionary<GameTag, int> { [GameTag.TAG_ONE_TURN_EFFECT] = 1 };
			snapshotTexts["WON_092he"] = "+2 Attack and <b>Windfury</b> this turn.";
			foreach (string fixId in snapshotFixes.Keys.Union(snapshotTexts.Keys))
			{
				int fixIndex = Array.FindIndex(cards, card => card.Id == fixId);
				if (fixIndex < 0)
					continue;
				Card previousFix = cards[fixIndex];
				Dictionary<GameTag, int> fix = snapshotFixes.TryGetValue(fixId, out Dictionary<GameTag, int> tags)
					? tags : new Dictionary<GameTag, int>();
				var mergedTags = new List<Tag>
				{
					new Tag(GameTag.CARDNAME, previousFix.Name),
					new Tag(GameTag.CARDTEXT, snapshotTexts.TryGetValue(fixId, out string text) ? text : previousFix.Text),
				};
				// A keyword removed in 251952 comes as 0 and is dropped: Card flags and IsBattleCryCard test presence.
				foreach (KeyValuePair<GameTag, int> tag in previousFix.Tags)
					if (!fix.TryGetValue(tag.Key, out int corrected))
						mergedTags.Add(new Tag(tag.Key, tag.Value));
					else if (corrected != 0)
						mergedTags.Add(new Tag(tag.Key, corrected));
				foreach (KeyValuePair<GameTag, int> tag in fix)
					if (!previousFix.Tags.ContainsKey(tag.Key) && tag.Value != 0)
						mergedTags.Add(new Tag(tag.Key, tag.Value));
				Tag[] previousRefTags = previousFix.RefTags.Select(tag => new Tag(
					fixId == "EX1_165" && tag.Key == GameTag.CHARGE ? GameTag.RUSH : tag.Key, tag.Value)).ToArray();
				cards[fixIndex] = new Card(fixId, previousFix.AssetId, mergedTags.ToArray(),
					previousFix.PlayRequirements, previousFix.Entourage, previousRefTags);
			}

					// Snapshot 251952 rebalances Fire Plume Phoenix and gives both printings Beast as a second race.
			int phoenixIndex = Array.FindIndex(cards, card => card.Id == "UNG_084");
			if (phoenixIndex >= 0)
			{
				Card previous = cards[phoenixIndex];
				cards[phoenixIndex] = new Card("UNG_084", 41260,
					new Tag[] {
						new Tag(GameTag.CARDNAME, CardTextCatalog.Get("UNG_084", "CARDNAME", "XML255")),
						new Tag(GameTag.CARDTEXT, CardTextCatalog.Get("UNG_084", "CARDTEXT", "XML255")),
						new Tag(GameTag.COST, 4),
						new Tag(GameTag.CARD_SET, (int)CardSet.UNGORO),
						new Tag(GameTag.CLASS, (int)CardClass.NEUTRAL),
						new Tag(GameTag.CARDTYPE, (int)CardType.MINION),
						new Tag(GameTag.RARITY, (int)Rarity.COMMON),
						new Tag(GameTag.COLLECTIBLE, 1),
						new Tag(GameTag.ATK, 3),
						new Tag(GameTag.HEALTH, 4),
						new Tag(GameTag.CARDRACE, (int)Race.ELEMENTAL),
						new Tag(GameTag.BATTLECRY, 1)
					}, previous.PlayRequirements, previous.Entourage, Array.Empty<Tag>());
			}
			// minion races of snapshot 255130 (with the second race), after every rebuild above.
			Dictionary<string, Race[]> snapshotRaces = SnapshotStats.Races();
			foreach (Card card in cards)
			{
				if (card.Type == CardType.MINION && snapshotRaces.TryGetValue(card.Id, out Race[] races))
					card.SetRaces(races);
			}
			// Snapshot 255130 includes a hidden Core printing with the same text and cost.
			Card feast = Array.Find(cards, card => card.Id == "BT_427");
			var coreTags = feast.Tags.Select(tag => new Tag(tag.Key,
				tag.Key == GameTag.CARD_SET ? (int)CardSet.CORE_HIDDEN : tag.Value)).ToList();
			coreTags.Add(new Tag(GameTag.CARDNAME, feast.Name));
			coreTags.Add(new Tag(GameTag.CARDTEXT, feast.Text));
			Array.Resize(ref cards, cards.Length + 1);
			cards[cards.Length - 1] = new Card("CORE_BT_427", 69590, coreTags.ToArray(),
				new Dictionary<PlayReq, int>(), Array.Empty<string>(), Array.Empty<Tag>());

			var spellSchools = SpellSchoolMetadata.GetSchools();
			var corpseSpenders = SpellSchoolMetadata.GetCorpseSpenders();
			var impIds = AdditionalKeywordMetadata.GetImpIds();
			foreach (Card card in cards)
			{
				if (spellSchools.TryGetValue(card.Id, out int school))
					card.Tags[GameTag.SPELL_SCHOOL] = school;
				if (card.Id == "CATA_151")
					card.ColossalAppendages.AddRange(new[] { "CATA_151t", "CATA_151t1" });
				if (card.Id == "CATA_151t")
					card.ColossalLimbOnLeft = true;
				if (card.Id == "JAM_015t3")
					card.Tags[(GameTag)90321] = 1;
				if (card.Id == RecipeCardsGen.Wonderful || card.Id == RecipeCardsGen.Evil)
					card.Tags[GameTag.DECK_RULE_MOD_DECK_SIZE] = 1;
				if (impIds.Contains(card.Id))
					card.Tags[(GameTag)1965] = 1;
				if (corpseSpenders.Contains(card.Id))
					card.Tags[GameTag.CORPSE_SPENDER] = 1;
			}
			return cards;
		}
	}
}
