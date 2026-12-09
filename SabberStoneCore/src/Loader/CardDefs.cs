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
using System.Collections.Generic;
using SabberStoneCore.CardSets;
using SabberStoneCore.CardSets.Adventure;
using SabberStoneCore.CardSets.Standard;

//using SabberStoneCore.CardSets.TavernBrawl;
//using SabberStoneCore.CardSets.Adventure;

namespace SabberStoneCore.src.Loader
{
	///// <summary>
	///// Interface for instances which support delayed removal.
	///// This interface is used to remove <see cref="OldEnchant"/>s after various
	///// effects were calculated.
	///// </summary>
	///// <seealso cref="Game.LazyRemoves"/>
	//public interface ILazyRemove
	//{
	//	/// <summary>Initiates removal of the implemented type.
	//	/// The instance will remove itself from the game.
	//	/// </summary>
	//	void Remove();
	//}

	internal class CardDefs
	{
		private static CardDefs _instance;

		/// <summary>
		/// Contains all defined powers.
		/// The index is the CARDID of the card which powers are defined.
		/// </summary>
		private readonly Dictionary<string, CardDef> _cardDefsDic;

		/// <summary>
		/// Private constructor as per Singleton pattern.
		/// </summary>
		private CardDefs()
		{
			_cardDefsDic = new Dictionary<string, CardDef>();

			// Standard
			CoreCardsGen.AddAll(_cardDefsDic);
			Expert1CardsGen.AddAll(_cardDefsDic);

			GilneasCardsGen.AddAll(_cardDefsDic);
			BoomsdayCardsGen.AddAll(_cardDefsDic);
			TrollCardsGen.AddAll(_cardDefsDic);
			DalaranCardsGen.AddAll(_cardDefsDic);
			UldumCardsGen.AddAll(_cardDefsDic);
			DragonsCardsGen.AddAll(_cardDefsDic);
			ScholomanceCardsGen.AddAll(_cardDefsDic);
			ClassicNativeCardsGen.AddAll(_cardDefsDic);

			// Rest
			NaxxCardsGen.AddAll(_cardDefsDic);
			GvgCardsGen.AddAll(_cardDefsDic);
			BrmCardsGen.AddAll(_cardDefsDic);
			TgtCardsGen.AddAll(_cardDefsDic);
			LoeCardsGen.AddAll(_cardDefsDic);
			GangsCardsGen.AddAll(_cardDefsDic);
			KaraCardsGen.AddAll(_cardDefsDic);
			OgCardsGen.AddAll(_cardDefsDic);
			UngoroCardsGen.AddAll(_cardDefsDic);
			IcecrownCardsGen.AddAll(_cardDefsDic);
			LootapaloozaCardsGen.AddAll(_cardDefsDic);

			HofCardsGen.AddAll(_cardDefsDic);
			// The card aliases draw behavior from every registered set, so add
			// them only after all registered CardDef sources are available.
			UnregisteredCardsGen.AddAll(_cardDefsDic);
			DeathKnightCardsGen.AddAll(_cardDefsDic);
			OutcastCardsGen.AddAll(_cardDefsDic);
			SpellburstGroupACardsGen.AddAll(_cardDefsDic);
			SpellburstGroupBCardsGen.AddAll(_cardDefsDic);
			MultiKeywordCardsGen.AddAll(_cardDefsDic);
			KeywordExpansionCardsGen.AddAll(_cardDefsDic);
			DormantCardsGen.AddAll(_cardDefsDic);
			LegacyKeywordExpansionCardsGen.AddAll(_cardDefsDic);
			KeywordContinuationCardsGen.AddAll(_cardDefsDic);
			CombatKeywordContinuationCardsGen.AddAll(_cardDefsDic);
			TitanCardsGen.AddAll(_cardDefsDic);
			CombatCardsGen.AddAll(_cardDefsDic);
			DormantContinuationCardsGen.AddAll(_cardDefsDic);
			KeywordCardsGen.AddAll(_cardDefsDic);
			FiveKeywordCardsGen.AddAll(_cardDefsDic);
			FixedSummonsCardsGen.AddAll(_cardDefsDic);
			DeterministicDeathrattlesCardsGen.AddAll(_cardDefsDic);
			SimpleEffectsCardsGen.AddAll(_cardDefsDic);
			ConditionalBattlecriesCardsGen.AddAll(_cardDefsDic);
			WeaponsLocationsCardsGen.AddAll(_cardDefsDic);
			DiscoverPoolsCardsGen.AddAll(_cardDefsDic);
			CopyTransformCardsGen.AddAll(_cardDefsDic);
			RandomPoolCardsGen.AddAll(_cardDefsDic);
			HistoryCountersCardsGen.AddAll(_cardDefsDic);
			CountersThresholdsCardsGen.AddAll(_cardDefsDic);
			PersistentAurasCardsGen.AddAll(_cardDefsDic);
			SecretsCardsGen.AddAll(_cardDefsDic);
			BattlecryDirectCardsGen.AddAll(_cardDefsDic);
			BattlecryConditionalCardsGen.AddAll(_cardDefsDic);
			SummonDeathrattleCardsGen.AddAll(_cardDefsDic);
			AuraTriggerCardsGen.AddAll(_cardDefsDic);
			LegacyStubsCardsGen.AddAll(_cardDefsDic);
			AldrachiWarbladesOutcastCardsGen.AddAll(_cardDefsDic);
			DriftVanillaCardsGen.AddAll(_cardDefsDic);
			ReworkedCardsGen.AddAll(_cardDefsDic);
			PrimeCardsGen.AddAll(_cardDefsDic);
			DiscardCardsGen.AddAll(_cardDefsDic);
			DrawCardsGen.AddAll(_cardDefsDic);
			TypedDrawCardsGen.AddAll(_cardDefsDic);
			MinionsCardsGen.AddAll(_cardDefsDic);
			SpellsCardsGen.AddAll(_cardDefsDic);
			CostsCardsGen.AddAll(_cardDefsDic);
			TheUnseenAtlasDrawCardsGen.AddAll(_cardDefsDic);
			LibramCardsGen.AddAll(_cardDefsDic);
			FanottemLordOfTheOperaCostsCardsGen.AddAll(_cardDefsDic);
			MiracleSalesmanMinionsCardsGen.AddAll(_cardDefsDic);
			DominoEffectSpellsCardsGen.AddAll(_cardDefsDic);
			GoldwingMinionsCardsGen.AddAll(_cardDefsDic);
			TriggersCardsGen.AddAll(_cardDefsDic);
			KindlingElementalCostsCardsGen.AddAll(_cardDefsDic);
			AcupunctureSpellsCardsGen.AddAll(_cardDefsDic);
			ChoicesCardsGen.AddAll(_cardDefsDic);
			TemporaryCardsGen.AddAll(_cardDefsDic);
			TheLostCityKindredCardsGen.AddAll(_cardDefsDic);
			ImbueCardsGen.AddAll(_cardDefsDic);
			DarkGiftCardsGen.AddAll(_cardDefsDic);
			QuestlineCardsGen.AddAll(_cardDefsDic);
			CataclysmHeraldCardsGen.AddAll(_cardDefsDic);
			ShatterCardsGen.AddAll(_cardDefsDic);
			PrepareCardsGen.AddAll(_cardDefsDic);
			TouristCardsGen.AddAll(_cardDefsDic);
			BonusCardsGen.AddAll(_cardDefsDic);
			ExcavateCardsGen.AddAll(_cardDefsDic);
			SmallCardsGen.AddAll(_cardDefsDic);
			StarshipCardsGen.AddAll(_cardDefsDic);
			RewindCardsGen.AddAll(_cardDefsDic);
			DeckRuleCardsGen.AddAll(_cardDefsDic);
			StartOfGameCardsGen.AddAll(_cardDefsDic);
			LocationsCardsGen.AddAll(_cardDefsDic);
			DeckOrderCardsGen.AddAll(_cardDefsDic);
			CountersCardsGen.AddAll(_cardDefsDic);
			CounterCopiesCardsGen.AddAll(_cardDefsDic);
			RazorscaleCoreCardsGen.AddAll(_cardDefsDic);
			EffectsCardsGen.AddAll(_cardDefsDic);
			CraftHandCardsGen.AddAll(_cardDefsDic);
			OldGodCardsGen.AddAll(_cardDefsDic);
			AssembleCardsGen.AddAll(_cardDefsDic);
			StrangeEnergyMinionsCardsGen.AddAll(_cardDefsDic);
			SearingTotemTriggersCardsGen.AddAll(_cardDefsDic);
			FanTheHammerSpellsCardsGen.AddAll(_cardDefsDic);
			VolumeCardsGen.AddAll(_cardDefsDic);
			TheCoinMinionsCardsGen.AddAll(_cardDefsDic);
			BrittleboneBuccaneerTriggersCardsGen.AddAll(_cardDefsDic);
			SilentStrikeSpellsCardsGen.AddAll(_cardDefsDic);
			DamageCardsGen.AddAll(_cardDefsDic);
			VitalitySurgeDrawCardsGen.AddAll(_cardDefsDic);
			DiscoverCardsGen.AddAll(_cardDefsDic);
			TriggerCardsGen.AddAll(_cardDefsDic);
			BuffCardsGen.AddAll(_cardDefsDic);
			SummonCardsGen.AddAll(_cardDefsDic);
			BattlewornVanguardTriggerCardsGen.AddAll(_cardDefsDic);
			MiscCardsGen.AddAll(_cardDefsDic);
			HandAndPlayCardsGen.AddAll(_cardDefsDic);
			AstralAutomatonCardsGen.AddAll(_cardDefsDic);
			ThirdCardsGen.AddAll(_cardDefsDic);
			DurationCardsGen.AddAll(_cardDefsDic);
			QuestCardsGen.AddAll(_cardDefsDic);
			OtherCardsGen.AddAll(_cardDefsDic);
			LightOfTheNewMoonCardsGen.AddAll(_cardDefsDic);
			NatureStudiesPoolsCardsGen.AddAll(_cardDefsDic);
			SimpleCardsGen.AddAll(_cardDefsDic);
			ShadowCardsGen.AddAll(_cardDefsDic);
			RitualCardsGen.AddAll(_cardDefsDic);
			BloodfiendDeathKnightCardsGen.AddAll(_cardDefsDic);
			HandCardsGen.AddAll(_cardDefsDic);
			ArmorCardsGen.AddAll(_cardDefsDic);
			PersistentCardsGen.AddAll(_cardDefsDic);
			LarvaCardsGen.AddAll(_cardDefsDic);
			SchoolsCardsGen.AddAll(_cardDefsDic);
			MotherCardsGen.AddAll(_cardDefsDic);
			DrawnCardsGen.AddAll(_cardDefsDic);
			BeCardsGen.AddAll(_cardDefsDic);
			EscapefromVioletHoldSimpleCardsGen.AddAll(_cardDefsDic);
			EscapefromVioletHoldPrepareCardsGen.AddAll(_cardDefsDic);
			CannoneerCardsGen.AddAll(_cardDefsDic);
			ImpCardsGen.AddAll(_cardDefsDic);
			TripwireCardsGen.AddAll(_cardDefsDic);
			TransformCardsGen.AddAll(_cardDefsDic);
			EscapefromVioletHoldDeathKnightCardsGen.AddAll(_cardDefsDic);
			RebornCardsGen.AddAll(_cardDefsDic);
			HandDeckCardsGen.AddAll(_cardDefsDic);
			EscapefromVioletHoldCountersCardsGen.AddAll(_cardDefsDic);
			DragonscaleArmamentsSpellsCardsGen.AddAll(_cardDefsDic);
			LoGoshBloodFighterMinionsCardsGen.AddAll(_cardDefsDic);
			DeathrattleCardsGen.AddAll(_cardDefsDic);
			TokenAndEnchantmentDefinitions.AddAll(_cardDefsDic);
			TimeTravelCardsGen.AddAll(_cardDefsDic);
			CataclysmSpecialCardsGen.AddAll(_cardDefsDic);
			FacelessReplicatorCardsGen.AddAll(_cardDefsDic);
			UnknownVoyagerCardsGen.AddAll(_cardDefsDic);
			CreatureOfTheSacredCaveCardsGen.AddAll(_cardDefsDic);
			FortuneCardsGen.AddAll(_cardDefsDic);
			TheLostCityCardsGen.AddAll(_cardDefsDic);
			CrystalTuskCardsGen.AddAll(_cardDefsDic);
			WingedAberrationCardsGen.AddAll(_cardDefsDic);
			AnduinsGiftCardsGen.AddAll(_cardDefsDic);
			SummoningWardCardsGen.AddAll(_cardDefsDic);
			NeonInnovationCardsGen.AddAll(_cardDefsDic);
			BloodboundImpCardsGen.AddAll(_cardDefsDic);
			ChronicleKeeperCardsGen.AddAll(_cardDefsDic);
			RivendareWarriderCardsGen.AddAll(_cardDefsDic);
			CoilfangConstrictorCardsGen.AddAll(_cardDefsDic);
			DeckHandAndBoardCardsGen.AddAll(_cardDefsDic);
			LeylineCompanionCardsGen.AddAll(_cardDefsDic);
			StarCraftCardsGen.AddAll(_cardDefsDic);
			HeroPowerRelicCardsGen.AddAll(_cardDefsDic);
			ColossalCardsGen.AddAll(_cardDefsDic);
			EmeraldDreamTimeCardsGen.AddAll(_cardDefsDic);
			CarveCardsGen.AddAll(_cardDefsDic);
			SecondHeroPowerCardsGen.AddAll(_cardDefsDic);
			SummonerDarkmarrowTouristCardsGen.AddAll(_cardDefsDic);
			AttackVictimsCardsGen.AddAll(_cardDefsDic);
			NythendraCardsGen.AddAll(_cardDefsDic);
			ShroomscavateCardsGen.AddAll(_cardDefsDic);
			DeathwardenCardsGen.AddAll(_cardDefsDic);
			RedAspectEssenceCardsGen.AddAll(_cardDefsDic);
			GodfatherKazakusCardsGen.AddAll(_cardDefsDic);
			HistoryAndCostCardsGen.AddAll(_cardDefsDic);
			MovementOfEnvyCardsGen.AddAll(_cardDefsDic);
			BloodPlagueCardsGen.AddAll(_cardDefsDic);
			WhirlingBladesCardsGen.AddAll(_cardDefsDic);
			IntimidatedCardsGen.AddAll(_cardDefsDic);
			DeadlyAdventurerCardsGen.AddAll(_cardDefsDic);
			CardTTN450tCardsGen.AddAll(_cardDefsDic);
			BrickByBrickCardsGen.AddAll(_cardDefsDic);
			RajhCardsGen.AddAll(_cardDefsDic);
			FacelessLackeyCardsGen.AddAll(_cardDefsDic);
			UnfortunateSoulCardsGen.AddAll(_cardDefsDic);
			BananaCardsGen.AddAll(_cardDefsDic);
			IllidariInitiateCardsGen.AddAll(_cardDefsDic);
			MelomaniaCardsGen.AddAll(_cardDefsDic);
			TomeTranslatorCardsGen.AddAll(_cardDefsDic);
			QuarantineCardsGen.AddAll(_cardDefsDic);
			PoolsCardsGen.AddAll(_cardDefsDic);
			HeraldCardsGen.AddAll(_cardDefsDic);
			AnomaliesCardsGen.AddAll(_cardDefsDic);
			CreationCardsGen.AddAll(_cardDefsDic);
			CeaselessCardsGen.AddAll(_cardDefsDic);
			TreasuresCardsGen.AddAll(_cardDefsDic);
			TechDependenciesCardsGen.AddAll(_cardDefsDic);
			MimironCardsGen.AddAll(_cardDefsDic);
			WisdomballCardsGen.AddAll(_cardDefsDic);
			LaughingSisterCardsGen.AddAll(_cardDefsDic);
			RestInPeaceCardsGen.AddAll(_cardDefsDic);
			StickybombSaboteurCardsGen.AddAll(_cardDefsDic);
			AngstyRhapsodyCardsGen.AddAll(_cardDefsDic);
			LesserSpinelSpellstoneCardsGen.AddAll(_cardDefsDic);
			ChaoticTendrilCardsGen.AddAll(_cardDefsDic);
			BarakKodobaneCardsGen.AddAll(_cardDefsDic);
			WealthRedistributorCardsGen.AddAll(_cardDefsDic);
			DarkmoonFaireCardsGen.AddAll(_cardDefsDic);
			BattleOfTheBandsCardsGen.AddAll(_cardDefsDic);
			LoudTotemcarverCardsGen.AddAll(_cardDefsDic);
			EngineCrewmateCardsGen.AddAll(_cardDefsDic);
			SpaceCardsGen.AddAll(_cardDefsDic);
			AirSupportCardsGen.AddAll(_cardDefsDic);
			WhizbangsWorkshopCardsGen.AddAll(_cardDefsDic);
			OnyxianWarderCardsGen.AddAll(_cardDefsDic);
			VikingCardsGen.AddAll(_cardDefsDic);
			OskCardsGen.AddAll(_cardDefsDic);
			ServiceAceCardsGen.AddAll(_cardDefsDic);
			CardWC034tCardsGen.AddAll(_cardDefsDic);
			LightsteedCardsGen.AddAll(_cardDefsDic);
			BreadCardsGen.AddAll(_cardDefsDic);
			MechanizedMagmaCardsGen.AddAll(_cardDefsDic);
			UnderbrushTrackerCardsGen.AddAll(_cardDefsDic);
			KindredCardsGen.AddAll(_cardDefsDic);
			EudoraCardsGen.AddAll(_cardDefsDic);
			WhizbangCardsGen.AddAll(_cardDefsDic);
			SwampqueenCardsGen.AddAll(_cardDefsDic);
			BrukanCardsGen.AddAll(_cardDefsDic);
			ComplexACardsGen.AddAll(_cardDefsDic);
			ComplexBCardsGen.AddAll(_cardDefsDic);
			ComplexCCardsGen.AddAll(_cardDefsDic);
			AlteracCardsGen.AddAll(_cardDefsDic);
			ZilliaxCardsGen.AddAll(_cardDefsDic);
			DeckRewardsCardsGen.AddAll(_cardDefsDic);
			RiffCardsGen.AddAll(_cardDefsDic);
			RamTamerCardsGen.AddAll(_cardDefsDic);
			SpellCardsGen.AddAll(_cardDefsDic);
			AuraCardsGen.AddAll(_cardDefsDic);
			SpecialCardsGen.AddAll(_cardDefsDic);
			RecipeCardsGen.AddAll(_cardDefsDic);
			QueueCardsGen.AddAll(_cardDefsDic);
			GolemCardsGen.AddAll(_cardDefsDic);
			AlteracValleyCardsGen.AddAll(_cardDefsDic);
			BarrensCardsGen.AddAll(_cardDefsDic);
			OutlandACardsGen.AddAll(_cardDefsDic);
			OutlandBCardsGen.AddAll(_cardDefsDic);
			SkittishSaucierCardsGen.AddAll(_cardDefsDic);
			DarkmoonACardsGen.AddAll(_cardDefsDic);
			DarkmoonBCardsGen.AddAll(_cardDefsDic);
			AspectsEmbraceCardsGen.AddAll(_cardDefsDic);
			FestivalACardsGen.AddAll(_cardDefsDic);
			WildBCardsGen.AddAll(_cardDefsDic);
			SpaceSpaceCardsGen.AddAll(_cardDefsDic);
			BandsCardsGen.AddAll(_cardDefsDic);
			LegacyCardsGen.AddAll(_cardDefsDic);
			ReplayCardsGen.AddAll(_cardDefsDic);
			RoshamboCardsGen.AddAll(_cardDefsDic);
			DruidOfTheSaberCardsGen.AddAll(_cardDefsDic);
			WhizbangsWorkshopWhizbangCardsGen.AddAll(_cardDefsDic);
			LateCardsGen.AddAll(_cardDefsDic);
			LichMiniCardsGen.AddAll(_cardDefsDic);
			OpeningCardsGen.AddAll(_cardDefsDic);
			TransferStudentCardsGen.AddAll(_cardDefsDic);
			ScholoCardsGen.AddAll(_cardDefsDic);
			SoulFragmentCardsGen.AddAll(_cardDefsDic);
			BanelingBarrageSpaceCardsGen.AddAll(_cardDefsDic);
			ScholomanceScholoCardsGen.AddAll(_cardDefsDic);
			SpaceOpeningCardsGen.AddAll(_cardDefsDic);
			StormwindSpecialCardsGen.AddAll(_cardDefsDic);
			QuestSpecialCardsGen.AddAll(_cardDefsDic);
			StormwindHooksCardsGen.AddAll(_cardDefsDic);
			TidesSupportCardsGen.AddAll(_cardDefsDic);
			StormwindCardsGen.AddAll(_cardDefsDic);
			TidesCardsGen.AddAll(_cardDefsDic);
			ToyCardsGen.AddAll(_cardDefsDic);
			TlcCardsGen.AddAll(_cardDefsDic);
			TimeCardsGen.AddAll(_cardDefsDic);
			CavernsCardsGen.AddAll(_cardDefsDic);
			PerilsBoardCardsGen.AddAll(_cardDefsDic);
			PerilsMechanicsCardsGen.AddAll(_cardDefsDic);
			PerilsReplayCardsGen.AddAll(_cardDefsDic);
			SunkenCardsGen.AddAll(_cardDefsDic);
			SunkenClosingCardsGen.AddAll(_cardDefsDic);
			TitansClosingCardsGen.AddAll(_cardDefsDic);
			TitansBatchACardsGen.AddAll(_cardDefsDic);
			WondersCardsGen.AddAll(_cardDefsDic);
			WorkshopCardsGen.AddAll(_cardDefsDic);
			YearEndCardsGen.AddAll(_cardDefsDic);
			YearEndClosingCardsGen.AddAll(_cardDefsDic);
			DarkmoonRacesCardsGen.AddAll(_cardDefsDic);
			GalakrondAwakeningCardsGen.AddAll(_cardDefsDic);
			BadlandsCardsGen.AddAll(_cardDefsDic);
			HeroesCardsGen.AddAll(_cardDefsDic);
			LichCardsGen.AddAll(_cardDefsDic);
			RevCardsGen.AddAll(_cardDefsDic);

			// Tavern Brawl
			//TbCardsGen.AddAll(_powerDic);

			// ****************************************
			// * DO NOT UNCOMMENT THEM BEFORE REMOVING
			// * REDUNDANT CARD IMPLEMENTATIONS IN THE
			// * ADV SET!!!
			// ****************************************
			// Adventure
			//BrmCardsGenAdv.AddAll(_powerDic);
			//NaxxCardsGenAdv.AddAll(_powerDic);
			//LoeCardsGenAdv.AddAll(_powerDic);
			//KaraCardsGenAdv.AddAll(_powerDic);
			//IcecrownCardsGenAdv.AddAll(_powerDic);
			//LootapaloozaCardsGenAdv.AddAll(_cardDefsDic);
		}

		/// <summary>
		/// Use the Singleton pattern to provide the same powers to each requester.
		/// </summary>
		public static CardDefs Instance => _instance ?? (_instance = new CardDefs());

		/// <summary>
		/// 
		/// </summary>
		/// <returns></returns>
		public IReadOnlyDictionary<string, CardDef> Get => _cardDefsDic;
	}
}
