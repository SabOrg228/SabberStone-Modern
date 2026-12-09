// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using Xunit;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>Checks registered card effects through legal game actions.</summary>
	public sealed class UnregisteredCardsTest
	{
		[Fact]
		public void Unregistered_CORE_AT_055()
		{
			AssertAliasPlayable("CORE_AT_055", "AT_055");
		}

		[Fact]
		public void Unregistered_CORE_AT_062()
		{
			AssertAliasPlayable("CORE_AT_062", "AT_062");
		}

		[Fact]
		public void Unregistered_CORE_AT_064()
		{
			AssertAliasPlayable("CORE_AT_064", "AT_064");
		}

		[Fact]
		public void Unregistered_CORE_BOT_222()
		{
			AssertAliasPlayable("CORE_BOT_222", "BOT_222");
		}

		[Fact]
		public void Unregistered_CORE_BOT_256()
		{
			AssertAliasPlayable("CORE_BOT_256", "BOT_256");
		}

		[Fact]
		public void Unregistered_CORE_BOT_451()
		{
			AssertAliasPlayable("CORE_BOT_451", "BOT_451");
		}

		[Fact]
		public void Unregistered_CORE_BOT_576()
		{
			AssertAliasPlayable("CORE_BOT_576", "BOT_576");
		}

		[Fact]
		public void Unregistered_CORE_BRM_013()
		{
			AssertAliasPlayable("CORE_BRM_013", "BRM_013");
		}

		[Fact]
		public void Unregistered_CORE_CFM_344()
		{
			AssertAliasPlayable("CORE_CFM_344", "CFM_344");
		}

		[Fact]
		public void Unregistered_CORE_CFM_604()
		{
			AssertAliasPlayable("CORE_CFM_604", "CFM_604");
		}

		[Fact]
		public void Unregistered_CORE_CFM_670()
		{
			AssertAliasPlayable("CORE_CFM_670", "CFM_670");
		}

		[Fact]
		public void Unregistered_CORE_CFM_753()
		{
			AssertAliasPlayable("CORE_CFM_753", "CFM_753");
		}

		[Fact]
		public void Unregistered_CORE_CFM_781()
		{
			AssertAliasPlayable("CORE_CFM_781", "CFM_781");
		}

		[Fact]
		public void Unregistered_CORE_CFM_790()
		{
			AssertAliasPlayable("CORE_CFM_790", "CFM_790");
		}

		[Fact]
		public void Unregistered_CORE_CS1_112()
		{
			AssertAliasPlayable("CORE_CS1_112", "CS1_112");
		}

		[Fact]
		public void Unregistered_CORE_CS1_130()
		{
			AssertAliasPlayable("CORE_CS1_130", "CS1_130");
		}

		[Fact]
		public void Unregistered_CORE_CS2_004()
		{
			AssertAliasPlayable("CORE_CS2_004", "CS2_004");
		}

		[Fact]
		public void Unregistered_CORE_CS2_009()
		{
			AssertAliasPlayable("CORE_CS2_009", "CS2_009");
		}

		[Fact]
		public void Unregistered_CORE_CS2_023()
		{
			AssertAliasPlayable("CORE_CS2_023", "CS2_023");
		}

		[Fact]
		public void Unregistered_CORE_CS2_024()
		{
			AssertAliasPlayable("CORE_CS2_024", "CS2_024");
		}

		[Fact]
		public void Unregistered_CORE_CS2_028()
		{
			AssertAliasPlayable("CORE_CS2_028", "CS2_028");
		}

		[Fact]
		public void Unregistered_CORE_CS2_029()
		{
			AssertAliasPlayable("CORE_CS2_029", "CS2_029");
		}

		[Fact]
		public void Unregistered_CORE_CS2_032()
		{
			AssertAliasPlayable("CORE_CS2_032", "CS2_032");
		}

		[Fact]
		public void Unregistered_CORE_CS2_042()
		{
			Card core = Cards.FromId("CORE_CS2_042");
			Card classic = Cards.FromId("CS2_042");
			Assert.True(core.Implemented);
			Assert.NotSame(classic.Power, core.Power); // Snapshot 251952: 4 damage vs classic 3.
			Assert.Equal("<b>Battlecry:</b> Deal 4 damage.", core.Text);
			PlayThroughLegalOptions(core);
		}

		[Fact]
		public void Unregistered_CORE_CS2_053()
		{
			AssertAliasPlayable("CORE_CS2_053", "CS2_053");
		}

		[Fact]
		public void Unregistered_CORE_CS2_062()
		{
			AssertAliasPlayable("CORE_CS2_062", "CS2_062");
		}

		[Fact]
		public void Unregistered_CORE_CS2_072()
		{
			AssertAliasPlayable("CORE_CS2_072", "CS2_072");
		}

		[Fact]
		public void Unregistered_CORE_CS2_074()
		{
			AssertAliasPlayable("CORE_CS2_074", "CS2_074");
		}

		[Fact]
		public void Unregistered_CORE_CS2_076()
		{
			AssertAliasPlayable("CORE_CS2_076", "CS2_076");
		}

		[Fact]
		public void Unregistered_CORE_CS2_093()
		{
			AssertAliasPlayable("CORE_CS2_093", "CS2_093");
		}

		[Fact]
		public void Unregistered_CORE_CS2_094()
		{
			AssertAliasPlayable("CORE_CS2_094", "CS2_094");
		}

		[Fact]
		public void Unregistered_CORE_CS2_108()
		{
			AssertAliasPlayable("CORE_CS2_108", "CS2_108");
		}

		[Fact]
		public void Unregistered_CORE_CS2_122()
		{
			AssertAliasPlayable("CORE_CS2_122", "CS2_122");
		}

		[Fact]
		public void Unregistered_CORE_CS2_188()
		{
			AssertAliasPlayable("CORE_CS2_188", "CS2_188");
		}

		[Fact]
		public void Unregistered_CORE_CS2_189()
		{
			AssertAliasPlayable("CORE_CS2_189", "CS2_189");
		}

		[Fact]
		public void Unregistered_CORE_CS2_222()
		{
			AssertAliasPlayable("CORE_CS2_222", "CS2_222");
		}

		[Fact]
		public void Unregistered_CORE_DAL_575()
		{
			AssertAliasPlayable("CORE_DAL_575", "DAL_575");
		}

		[Fact]
		public void Unregistered_CORE_DAL_720()
		{
			AssertAliasPlayable("CORE_DAL_720", "DAL_720");
		}

		[Fact]
		public void Unregistered_CORE_DS1_184()
		{
			AssertAliasPlayable("CORE_DS1_184", "DS1_184");
		}

		[Fact]
		public void Unregistered_CORE_DS1_185()
		{
			AssertAliasPlayable("CORE_DS1_185", "DS1_185");
		}

		[Fact]
		public void Unregistered_CORE_EX1_007()
		{
			AssertAliasPlayable("CORE_EX1_007", "EX1_007");
		}

		[Fact]
		public void Unregistered_CORE_EX1_011()
		{
			AssertAliasPlayable("CORE_EX1_011", "EX1_011");
		}

		[Fact]
		public void Unregistered_CORE_EX1_012()
		{
			AssertAliasPlayable("CORE_EX1_012", "EX1_012");
		}

		[Fact]
		public void Unregistered_CORE_EX1_014()
		{
			AssertAliasPlayable("CORE_EX1_014", "EX1_014");
		}

		[Fact]
		public void Unregistered_CORE_EX1_043()
		{
			AssertAliasPlayable("CORE_EX1_043", "EX1_043");
		}

		[Fact]
		public void Unregistered_CORE_EX1_058()
		{
			AssertAliasPlayable("CORE_EX1_058", "EX1_058");
		}

		[Fact]
		public void Unregistered_CORE_EX1_059()
		{
			AssertAliasPlayable("CORE_EX1_059", "EX1_059");
		}

		[Fact]
		public void Unregistered_CORE_EX1_082()
		{
			AssertAliasPlayable("CORE_EX1_082", "EX1_082");
		}

		[Fact]
		public void Unregistered_CORE_EX1_096()
		{
			AssertAliasPlayable("CORE_EX1_096", "EX1_096");
		}

		[Fact]
		public void Unregistered_CORE_EX1_100()
		{
			AssertAliasPlayable("CORE_EX1_100", "EX1_100");
		}

		[Fact]
		public void Unregistered_CORE_EX1_103()
		{
			AssertAliasPlayable("CORE_EX1_103", "EX1_103");
		}

		[Fact]
		public void Unregistered_CORE_EX1_110()
		{
			AssertAliasPlayable("CORE_EX1_110", "EX1_110");
		}

		[Fact]
		public void Unregistered_CORE_EX1_129()
		{
			AssertAliasPlayable("CORE_EX1_129", "EX1_129");
		}

		[Fact]
		public void Unregistered_CORE_EX1_131()
		{
			AssertAliasPlayable("CORE_EX1_131", "EX1_131");
		}

		[Fact]
		public void Unregistered_CORE_EX1_134()
		{
			AssertAliasPlayable("CORE_EX1_134", "EX1_134");
		}

		[Fact]
		public void Unregistered_CORE_EX1_145()
		{
			AssertAliasPlayable("CORE_EX1_145", "EX1_145");
		}

		[Fact]
		public void Unregistered_CORE_EX1_154()
		{
			AssertAliasPlayable("CORE_EX1_154", "EX1_154");
		}

		[Fact]
		public void Unregistered_CORE_EX1_160()
		{
			AssertAliasPlayable("CORE_EX1_160", "EX1_160");
		}

		[Fact]
		public void Unregistered_CORE_EX1_162()
		{
			AssertAliasPlayable("CORE_EX1_162", "EX1_162");
		}

		[Fact]
		public void Unregistered_CORE_EX1_169()
		{
			AssertAliasPlayable("CORE_EX1_169", "EX1_169");
		}

		[Fact]
		public void Unregistered_CORE_EX1_189()
		{
			AssertAliasPlayable("CORE_EX1_189", "EX1_189");
		}

		[Fact]
		public void Unregistered_CORE_EX1_238()
		{
			AssertAliasPlayable("CORE_EX1_238", "EX1_238");
		}

		[Fact]
		public void Unregistered_CORE_EX1_246()
		{
			AssertAliasPlayable("CORE_EX1_246", "EX1_246");
		}

		[Fact]
		public void Unregistered_CORE_EX1_259()
		{
			AssertAliasPlayable("CORE_EX1_259", "EX1_259");
		}

		[Fact]
		public void Unregistered_CORE_EX1_278()
		{
			AssertAliasPlayable("CORE_EX1_278", "EX1_278");
		}

		[Fact]
		public void Unregistered_CORE_EX1_287()
		{
			AssertAliasPlayable("CORE_EX1_287", "EX1_287");
		}

		[Fact]
		public void Unregistered_CORE_EX1_289()
		{
			AssertAliasPlayable("CORE_EX1_289", "EX1_289");
		}

		[Fact]
		public void Unregistered_CORE_EX1_302()
		{
			AssertAliasPlayable("CORE_EX1_302", "EX1_302");
		}

		[Fact]
		public void Unregistered_CORE_EX1_309()
		{
			AssertAliasPlayable("CORE_EX1_309", "EX1_309");
		}

		[Fact]
		public void Unregistered_CORE_EX1_310()
		{
			AssertAliasPlayable("CORE_EX1_310", "EX1_310");
		}

		[Fact]
		public void Unregistered_CORE_EX1_312()
		{
			AssertAliasPlayable("CORE_EX1_312", "EX1_312");
		}

		[Fact]
		public void Unregistered_CORE_EX1_319()
		{
			AssertAliasPlayable("CORE_EX1_319", "EX1_319");
		}

		[Fact]
		public void Unregistered_CORE_EX1_362()
		{
			AssertAliasPlayable("CORE_EX1_362", "EX1_362");
		}

		[Fact]
		public void Unregistered_CORE_EX1_391()
		{
			AssertAliasPlayable("CORE_EX1_391", "EX1_391");
		}

		[Fact]
		public void Unregistered_CORE_EX1_414()
		{
			AssertAliasPlayable("CORE_EX1_414", "EX1_414");
		}

		[Fact]
		public void Unregistered_CORE_EX1_506()
		{
			AssertAliasPlayable("CORE_EX1_506", "EX1_506");
		}

		[Fact]
		public void Unregistered_CORE_EX1_507()
		{
			AssertAliasPlayable("CORE_EX1_507", "EX1_507");
		}

		[Fact]
		public void Unregistered_CORE_EX1_509()
		{
			AssertAliasPlayable("CORE_EX1_509", "EX1_509");
		}

		[Fact]
		public void Unregistered_CORE_EX1_559()
		{
			AssertAliasPlayable("CORE_EX1_559", "EX1_559");
		}

		[Fact]
		public void Unregistered_CORE_EX1_604()
		{
			AssertAliasPlayable("CORE_EX1_604", "EX1_604");
		}

		[Fact]
		public void Unregistered_CORE_EX1_606()
		{
			AssertAliasPlayable("CORE_EX1_606", "EX1_606");
		}

		[Fact]
		public void Unregistered_CORE_EX1_610()
		{
			AssertAliasPlayable("CORE_EX1_610", "EX1_610");
		}

		[Fact]
		public void Unregistered_CORE_EX1_611()
		{
			AssertAliasPlayable("CORE_EX1_611", "EX1_611");
		}

		[Fact]
		public void Unregistered_CORE_EX1_619()
		{
			AssertAliasPlayable("CORE_EX1_619", "EX1_619");
		}

		[Fact]
		public void Unregistered_CORE_GIL_531()
		{
			AssertAliasPlayable("CORE_GIL_531", "GIL_531");
		}

		[Fact]
		public void Unregistered_CORE_GIL_534()
		{
			AssertAliasPlayable("CORE_GIL_534", "GIL_534");
		}

		[Fact]
		public void Unregistered_CORE_GIL_577()
		{
			AssertAliasPlayable("CORE_GIL_577", "GIL_577");
		}

		[Fact]
		public void Unregistered_CORE_GIL_622()
		{
			AssertAliasPlayable("CORE_GIL_622", "GIL_622");
		}

		[Fact]
		public void Unregistered_CORE_GIL_623()
		{
			AssertAliasPlayable("CORE_GIL_623", "GIL_623");
		}

		[Fact]
		public void Unregistered_CORE_GIL_836()
		{
			AssertAliasPlayable("CORE_GIL_836", "GIL_836");
		}

		[Fact]
		public void Unregistered_CORE_GVG_059()
		{
			AssertAliasPlayable("CORE_GVG_059", "GVG_059");
		}

		[Fact]
		public void Unregistered_CORE_GVG_061()
		{
			AssertAliasPlayable("CORE_GVG_061", "GVG_061");
		}

		[Fact]
		public void Unregistered_CORE_GVG_103()
		{
			AssertAliasPlayable("CORE_GVG_103", "GVG_103");
		}

		[Fact]
		public void Unregistered_CORE_GVG_114()
		{
			AssertAliasPlayable("CORE_GVG_114", "GVG_114");
		}

		[Fact]
		public void Unregistered_CORE_ICC_055()
		{
			AssertAliasPlayable("CORE_ICC_055", "ICC_055");
		}

		[Fact]
		public void Unregistered_CORE_ICC_210()
		{
			AssertAliasPlayable("CORE_ICC_210", "ICC_210");
		}

		[Fact]
		public void Unregistered_CORE_ICC_214()
		{
			AssertAliasPlayable("CORE_ICC_214", "ICC_214");
		}

		[Fact]
		public void Unregistered_CORE_ICC_407()
		{
			AssertAliasPlayable("CORE_ICC_407", "ICC_407");
		}

		[Fact]
		public void Unregistered_CORE_KAR_057()
		{
			AssertAliasPlayable("CORE_KAR_057", "KAR_057");
		}

		[Fact]
		public void Unregistered_CORE_KAR_061()
		{
			AssertAliasPlayable("CORE_KAR_061", "KAR_061");
		}

		[Fact]
		public void Unregistered_CORE_KAR_062()
		{
			AssertAliasPlayable("CORE_KAR_062", "KAR_062");
		}

		[Fact]
		public void Unregistered_CORE_KAR_069()
		{
			AssertAliasPlayable("CORE_KAR_069", "KAR_069");
		}

		[Fact]
		public void Unregistered_CORE_KAR_077()
		{
			AssertAliasPlayable("CORE_KAR_077", "KAR_077");
		}

		[Fact]
		public void Unregistered_CORE_LOOT_013()
		{
			AssertAliasPlayable("CORE_LOOT_013", "LOOT_013");
		}

		[Fact]
		public void Unregistered_CORE_LOOT_044()
		{
			AssertAliasPlayable("CORE_LOOT_044", "LOOT_044");
		}

		[Fact]
		public void Unregistered_CORE_LOOT_309()
		{
			AssertAliasPlayable("CORE_LOOT_309", "LOOT_309");
		}

		[Fact]
		public void Unregistered_CORE_LOOT_368()
		{
			AssertAliasPlayable("CORE_LOOT_368", "LOOT_368");
		}

		[Fact]
		public void Unregistered_CORE_LOOT_413()
		{
			AssertAliasPlayable("CORE_LOOT_413", "LOOT_413");
		}

		[Fact]
		public void Unregistered_CORE_NEW1_018()
		{
			AssertAliasPlayable("CORE_NEW1_018", "NEW1_018");
		}

		[Fact]
		public void Unregistered_CORE_NEW1_020()
		{
			AssertAliasPlayable("CORE_NEW1_020", "NEW1_020");
		}

		[Fact]
		public void Unregistered_CORE_NEW1_021()
		{
			AssertAliasPlayable("CORE_NEW1_021", "NEW1_021");
		}

		[Fact]
		public void Unregistered_CORE_NEW1_022()
		{
			AssertAliasPlayable("CORE_NEW1_022", "NEW1_022");
		}

		[Fact]
		public void Unregistered_CORE_NEW1_027()
		{
			AssertAliasPlayable("CORE_NEW1_027", "NEW1_027");
		}

		[Fact]
		public void Unregistered_CORE_NEW1_031()
		{
			AssertAliasPlayable("CORE_NEW1_031", "NEW1_031");
		}

		[Fact]
		public void Unregistered_CORE_OG_031()
		{
			AssertAliasPlayable("CORE_OG_031", "OG_031");
		}

		[Fact]
		public void Unregistered_CORE_OG_044()
		{
			AssertAliasPlayable("CORE_OG_044", "OG_044");
		}

		[Fact]
		public void Unregistered_CORE_OG_149()
		{
			AssertAliasPlayable("CORE_OG_149", "OG_149");
		}

		[Fact]
		public void Unregistered_CORE_OG_211()
		{
			AssertAliasPlayable("CORE_OG_211", "OG_211");
		}

		[Fact]
		public void Unregistered_CORE_OG_218()
		{
			AssertAliasPlayable("CORE_OG_218", "OG_218");
		}

		[Fact]
		public void Unregistered_CORE_TRL_111()
		{
			AssertAliasPlayable("CORE_TRL_111", "TRL_111");
		}

		[Fact]
		public void Unregistered_CORE_TRL_240()
		{
			AssertAliasPlayable("CORE_TRL_240", "TRL_240");
		}

		[Fact]
		public void Unregistered_CORE_TRL_307()
		{
			AssertAliasPlayable("CORE_TRL_307", "TRL_307");
		}

		[Fact]
		public void Unregistered_CORE_TRL_900()
		{
			AssertAliasPlayable("CORE_TRL_900", "TRL_900");
		}

		[Fact]
		public void Unregistered_CORE_ULD_191()
		{
			AssertAliasPlayable("CORE_ULD_191", "ULD_191");
		}

		[Fact]
		public void Unregistered_CORE_ULD_271()
		{
			AssertAliasPlayable("CORE_ULD_271", "ULD_271");
		}

		[Fact]
		public void Unregistered_CORE_UNG_205()
		{
			AssertAliasPlayable("CORE_UNG_205", "UNG_205");
		}

		[Fact]
		public void Unregistered_CORE_UNG_809()
		{
			AssertAliasPlayable("CORE_UNG_809", "UNG_809");
		}

		[Fact]
		public void Unregistered_CORE_UNG_848()
		{
			AssertAliasPlayable("CORE_UNG_848", "UNG_848");
		}

		[Fact]
		public void Unregistered_CORE_UNG_912()
		{
			AssertAliasPlayable("CORE_UNG_912", "UNG_912");
		}

		[Fact]
		public void Unregistered_CORE_UNG_928()
		{
			AssertAliasPlayable("CORE_UNG_928", "UNG_928");
		}

		[Fact]
		public void Unregistered_CORE_UNG_952()
		{
			AssertAliasPlayable("CORE_UNG_952", "UNG_952");
		}

		[Fact]
		public void Unregistered_CORE_WON_337()
		{
			AssertAliasPlayable("CORE_WON_337", "KAR_091");
		}

		[Fact]
		public void Unregistered_CORE_WON_350()
		{
			AssertAliasPlayable("CORE_WON_350", "CFM_940");
		}

		[Fact]
		public void Unregistered_CORE_WON_351()
		{
			AssertAliasPlayable("CORE_WON_351", "CFM_325");
		}

		[Fact]
		public void Unregistered_Core_UNG_072()
		{
			AssertAliasPlayable("Core_UNG_072", "UNG_072");
		}

		[Fact]
		public void Unregistered_VAN_CS1_113()
		{
			AssertAliasPlayable("VAN_CS1_113", "CS1_113");
		}

		[Fact]
		public void Unregistered_VAN_CS1_129()
		{
			AssertAliasPlayable("VAN_CS1_129", "CS1_129");
		}

		[Fact]
		public void Unregistered_VAN_CS2_003()
		{
			AssertAliasPlayable("VAN_CS2_003", "CS2_003");
		}

		[Fact]
		public void Unregistered_VAN_CS2_004()
		{
			AssertAliasPlayable("VAN_CS2_004", "CS2_004");
		}

		[Fact]
		public void Unregistered_VAN_CS2_005()
		{
			AssertAliasPlayable("VAN_CS2_005", "CS2_005");
		}

		[Fact]
		public void Unregistered_VAN_CS2_007()
		{
			AssertAliasPlayable("VAN_CS2_007", "CS2_007");
		}

		[Fact]
		public void Unregistered_VAN_CS2_008()
		{
			AssertAliasPlayable("VAN_CS2_008", "CS2_008");
		}

		[Fact]
		public void Unregistered_VAN_CS2_011()
		{
			AssertAliasPlayable("VAN_CS2_011", "CS2_011");
		}

		[Fact]
		public void Unregistered_VAN_CS2_012()
		{
			AssertAliasPlayable("VAN_CS2_012", "CS2_012");
		}

		[Fact]
		public void Unregistered_VAN_CS2_013()
		{
			AssertAliasPlayable("VAN_CS2_013", "CS2_013");
		}

		[Fact]
		public void Unregistered_VAN_CS2_022()
		{
			AssertAliasPlayable("VAN_CS2_022", "CS2_022");
		}

		[Fact]
		public void Unregistered_VAN_CS2_023()
		{
			AssertAliasPlayable("VAN_CS2_023", "CS2_023");
		}

		[Fact]
		public void Unregistered_VAN_CS2_024()
		{
			AssertAliasPlayable("VAN_CS2_024", "CS2_024");
		}

		[Fact]
		public void Unregistered_VAN_CS2_025()
		{
			AssertAliasPlayable("VAN_CS2_025", "CS2_025");
		}

		[Fact]
		public void Unregistered_VAN_CS2_026()
		{
			AssertAliasPlayable("VAN_CS2_026", "CS2_026");
		}

		[Fact]
		public void Unregistered_VAN_CS2_027()
		{
			AssertAliasPlayable("VAN_CS2_027", "CS2_027");
		}

		[Fact]
		public void Unregistered_VAN_CS2_028()
		{
			AssertAliasPlayable("VAN_CS2_028", "CS2_028");
		}

		[Fact]
		public void Unregistered_VAN_CS2_029()
		{
			AssertAliasPlayable("VAN_CS2_029", "CS2_029");
		}

		[Fact]
		public void Unregistered_VAN_CS2_031()
		{
			AssertAliasPlayable("VAN_CS2_031", "CS2_031");
		}

		[Fact]
		public void Unregistered_VAN_CS2_037()
		{
			AssertAliasPlayable("VAN_CS2_037", "CS2_037");
		}

		[Fact]
		public void Unregistered_VAN_CS2_039()
		{
			AssertAliasPlayable("VAN_CS2_039", "CS2_039");
		}

		[Fact]
		public void Unregistered_VAN_CS2_041()
		{
			AssertAliasPlayable("VAN_CS2_041", "CS2_041");
		}

		[Fact]
		public void Unregistered_VAN_CS2_045()
		{
			AssertAliasPlayable("VAN_CS2_045", "CS2_045");
		}

		[Fact]
		public void Unregistered_VAN_CS2_046()
		{
			AssertAliasPlayable("VAN_CS2_046", "CS2_046");
		}

		[Fact]
		public void Unregistered_VAN_CS2_053()
		{
			AssertAliasPlayable("VAN_CS2_053", "CS2_053");
		}

		[Fact]
		public void Unregistered_VAN_CS2_057()
		{
			AssertAliasPlayable("VAN_CS2_057", "CS2_057");
		}

		[Fact]
		public void Unregistered_VAN_CS2_059()
		{
			AssertAliasPlayable("VAN_CS2_059", "CS2_059");
		}

		[Fact]
		public void Unregistered_VAN_CS2_061()
		{
			AssertAliasPlayable("VAN_CS2_061", "CS2_061");
		}

		[Fact]
		public void Unregistered_VAN_CS2_062()
		{
			AssertAliasPlayable("VAN_CS2_062", "CS2_062");
		}

		[Fact]
		public void Unregistered_VAN_CS2_063()
		{
			AssertAliasPlayable("VAN_CS2_063", "CS2_063");
		}

		[Fact]
		public void Unregistered_VAN_CS2_064()
		{
			AssertAliasPlayable("VAN_CS2_064", "CS2_064");
		}

		[Fact]
		public void Unregistered_VAN_CS2_072()
		{
			AssertAliasPlayable("VAN_CS2_072", "CS2_072");
		}

		[Fact]
		public void Unregistered_VAN_CS2_073()
		{
			AssertAliasPlayable("VAN_CS2_073", "CS2_073");
		}

		[Fact]
		public void Unregistered_VAN_CS2_074()
		{
			AssertAliasPlayable("VAN_CS2_074", "CS2_074");
		}

		[Fact]
		public void Unregistered_VAN_CS2_075()
		{
			AssertAliasPlayable("VAN_CS2_075", "CS2_075");
		}

		[Fact]
		public void Unregistered_VAN_CS2_076()
		{
			AssertAliasPlayable("VAN_CS2_076", "CS2_076");
		}

		[Fact]
		public void Unregistered_VAN_CS2_077()
		{
			AssertAliasPlayable("VAN_CS2_077", "CS2_077");
		}

		[Fact]
		public void Unregistered_VAN_CS2_084()
		{
			AssertAliasPlayable("VAN_CS2_084", "CS2_084");
		}

		[Fact]
		public void Unregistered_VAN_CS2_087()
		{
			AssertAliasPlayable("VAN_CS2_087", "CS2_087");
		}

		[Fact]
		public void Unregistered_VAN_CS2_092()
		{
			AssertAliasPlayable("VAN_CS2_092", "CS2_092");
		}

		[Fact]
		public void Unregistered_VAN_CS2_093()
		{
			AssertAliasPlayable("VAN_CS2_093", "CS2_093");
		}

		[Fact]
		public void Unregistered_VAN_CS2_094()
		{
			AssertAliasPlayable("VAN_CS2_094", "CS2_094");
		}

		[Fact]
		public void Unregistered_VAN_CS2_103()
		{
			AssertAliasPlayable("VAN_CS2_103", "CS2_103");
		}

		[Fact]
		public void Unregistered_VAN_CS2_104()
		{
			AssertAliasPlayable("VAN_CS2_104", "CS2_104");
		}

		[Fact]
		public void Unregistered_VAN_CS2_105()
		{
			AssertAliasPlayable("VAN_CS2_105", "CS2_105");
		}

		[Fact]
		public void Unregistered_VAN_CS2_108()
		{
			AssertAliasPlayable("VAN_CS2_108", "CS2_108");
		}

		[Fact]
		public void Unregistered_VAN_CS2_114()
		{
			AssertAliasPlayable("VAN_CS2_114", "CS2_114");
		}

		[Fact]
		public void Unregistered_VAN_CS2_117()
		{
			AssertAliasPlayable("VAN_CS2_117", "CS2_117");
		}

		[Fact]
		public void Unregistered_VAN_CS2_122()
		{
			AssertAliasPlayable("VAN_CS2_122", "CS2_122");
		}

		[Fact]
		public void Unregistered_VAN_CS2_141()
		{
			AssertAliasPlayable("VAN_CS2_141", "CS2_141");
		}

		[Fact]
		public void Unregistered_VAN_CS2_146()
		{
			AssertAliasPlayable("VAN_CS2_146", "CS2_146");
		}

		[Fact]
		public void Unregistered_VAN_CS2_147()
		{
			AssertAliasPlayable("VAN_CS2_147", "CS2_147");
		}

		[Fact]
		public void Unregistered_VAN_CS2_150()
		{
			AssertAliasPlayable("VAN_CS2_150", "CS2_150");
		}

		[Fact]
		public void Unregistered_VAN_CS2_151()
		{
			AssertAliasPlayable("VAN_CS2_151", "CS2_151");
		}

		[Fact]
		public void Unregistered_VAN_CS2_181()
		{
			AssertAliasPlayable("VAN_CS2_181", "CS2_181");
		}

		[Fact]
		public void Unregistered_VAN_CS2_188()
		{
			AssertAliasPlayable("VAN_CS2_188", "CS2_188");
		}

		[Fact]
		public void Unregistered_VAN_CS2_189()
		{
			AssertAliasPlayable("VAN_CS2_189", "CS2_189");
		}

		[Fact]
		public void Unregistered_VAN_CS2_196()
		{
			AssertAliasPlayable("VAN_CS2_196", "CS2_196");
		}

		[Fact]
		public void Unregistered_VAN_CS2_203()
		{
			AssertAliasPlayable("VAN_CS2_203", "CS2_203");
		}

		[Fact]
		public void Unregistered_VAN_CS2_222()
		{
			AssertAliasPlayable("VAN_CS2_222", "CS2_222");
		}

		[Fact]
		public void Unregistered_VAN_CS2_226()
		{
			AssertAliasPlayable("VAN_CS2_226", "CS2_226");
		}

		[Fact]
		public void Unregistered_VAN_CS2_227()
		{
			AssertAliasPlayable("VAN_CS2_227", "CS2_227");
		}

		[Fact]
		public void Unregistered_VAN_CS2_234()
		{
			AssertAliasPlayable("VAN_CS2_234", "CS2_234");
		}

		[Fact]
		public void Unregistered_VAN_CS2_235()
		{
			AssertAliasPlayable("VAN_CS2_235", "CS2_235");
		}

		[Fact]
		public void Unregistered_VAN_CS2_236()
		{
			AssertAliasPlayable("VAN_CS2_236", "CS2_236");
		}

		[Fact]
		public void Unregistered_VAN_CS2_237()
		{
			AssertAliasPlayable("VAN_CS2_237", "CS2_237");
		}

		[Fact]
		public void Unregistered_VAN_DS1_055()
		{
			AssertAliasPlayable("VAN_DS1_055", "DS1_055");
		}

		[Fact]
		public void Unregistered_VAN_DS1_070()
		{
			AssertAliasPlayable("VAN_DS1_070", "DS1_070");
		}

		[Fact]
		public void Unregistered_VAN_DS1_175()
		{
			AssertAliasPlayable("VAN_DS1_175", "DS1_175");
		}

		[Fact]
		public void Unregistered_VAN_DS1_178()
		{
			AssertAliasPlayable("VAN_DS1_178", "DS1_178");
		}

		[Fact]
		public void Unregistered_VAN_DS1_183()
		{
			AssertAliasPlayable("VAN_DS1_183", "DS1_183");
		}

		[Fact]
		public void Unregistered_VAN_DS1_185()
		{
			AssertAliasPlayable("VAN_DS1_185", "DS1_185");
		}

		[Fact]
		public void Unregistered_VAN_DS1_188()
		{
			AssertAliasPlayable("VAN_DS1_188", "DS1_188");
		}

		[Fact]
		public void Unregistered_VAN_DS1_233()
		{
			AssertAliasPlayable("VAN_DS1_233", "DS1_233");
		}

		[Fact]
		public void Unregistered_VAN_EX1_001()
		{
			AssertAliasPlayable("VAN_EX1_001", "EX1_001");
		}

		[Fact]
		public void Unregistered_VAN_EX1_004()
		{
			AssertAliasPlayable("VAN_EX1_004", "EX1_004");
		}

		[Fact]
		public void Unregistered_VAN_EX1_006()
		{
			AssertAliasPlayable("VAN_EX1_006", "EX1_006");
		}

		[Fact]
		public void Unregistered_VAN_EX1_007()
		{
			AssertAliasPlayable("VAN_EX1_007", "EX1_007");
		}

		[Fact]
		public void Unregistered_VAN_EX1_011()
		{
			AssertAliasPlayable("VAN_EX1_011", "EX1_011");
		}

		[Fact]
		public void Unregistered_VAN_EX1_012()
		{
			AssertAliasPlayable("VAN_EX1_012", "EX1_012");
		}

		[Fact]
		public void Unregistered_VAN_EX1_014()
		{
			AssertAliasPlayable("VAN_EX1_014", "EX1_014");
		}

		[Fact]
		public void Unregistered_VAN_EX1_015()
		{
			AssertAliasPlayable("VAN_EX1_015", "EX1_015");
		}

		[Fact]
		public void Unregistered_VAN_EX1_016()
		{
			AssertAliasPlayable("VAN_EX1_016", "EX1_016");
		}

		[Fact]
		public void Unregistered_VAN_EX1_019()
		{
			AssertAliasPlayable("VAN_EX1_019", "EX1_019");
		}

		[Fact]
		public void Unregistered_VAN_EX1_025()
		{
			AssertAliasPlayable("VAN_EX1_025", "EX1_025");
		}

		[Fact]
		public void Unregistered_VAN_EX1_029()
		{
			AssertAliasPlayable("VAN_EX1_029", "EX1_029");
		}

		[Fact]
		public void Unregistered_VAN_EX1_043()
		{
			AssertAliasPlayable("VAN_EX1_043", "EX1_043");
		}

		[Fact]
		public void Unregistered_VAN_EX1_044()
		{
			AssertAliasPlayable("VAN_EX1_044", "EX1_044");
		}

		[Fact]
		public void Unregistered_VAN_EX1_046()
		{
			AssertAliasPlayable("VAN_EX1_046", "EX1_046");
		}

		[Fact]
		public void Unregistered_VAN_EX1_048()
		{
			AssertAliasPlayable("VAN_EX1_048", "EX1_048");
		}

		[Fact]
		public void Unregistered_VAN_EX1_049()
		{
			AssertAliasPlayable("VAN_EX1_049", "EX1_049");
		}

		[Fact]
		public void Unregistered_VAN_EX1_050()
		{
			AssertAliasPlayable("VAN_EX1_050", "EX1_050");
		}

		[Fact]
		public void Unregistered_VAN_EX1_055()
		{
			AssertAliasPlayable("VAN_EX1_055", "EX1_055");
		}

		[Fact]
		public void Unregistered_VAN_EX1_057()
		{
			AssertAliasPlayable("VAN_EX1_057", "EX1_057");
		}

		[Fact]
		public void Unregistered_VAN_EX1_058()
		{
			AssertAliasPlayable("VAN_EX1_058", "EX1_058");
		}

		[Fact]
		public void Unregistered_VAN_EX1_059()
		{
			AssertAliasPlayable("VAN_EX1_059", "EX1_059");
		}

		[Fact]
		public void Unregistered_VAN_EX1_062()
		{
			AssertAliasPlayable("VAN_EX1_062", "EX1_062");
		}

		[Fact]
		public void Unregistered_VAN_EX1_066()
		{
			AssertAliasPlayable("VAN_EX1_066", "EX1_066");
		}

		[Fact]
		public void Unregistered_VAN_EX1_076()
		{
			AssertAliasPlayable("VAN_EX1_076", "EX1_076");
		}

		[Fact]
		public void Unregistered_VAN_EX1_080()
		{
			AssertAliasPlayable("VAN_EX1_080", "EX1_080");
		}

		[Fact]
		public void Unregistered_VAN_EX1_082()
		{
			AssertAliasPlayable("VAN_EX1_082", "EX1_082");
		}

		[Fact]
		public void Unregistered_VAN_EX1_083()
		{
			AssertAliasPlayable("VAN_EX1_083", "EX1_083");
		}

		[Fact]
		public void Unregistered_VAN_EX1_084()
		{
			AssertAliasPlayable("VAN_EX1_084", "EX1_084");
		}

		[Fact]
		public void Unregistered_VAN_EX1_089()
		{
			AssertAliasPlayable("VAN_EX1_089", "EX1_089");
		}

		[Fact]
		public void Unregistered_VAN_EX1_091()
		{
			AssertAliasPlayable("VAN_EX1_091", "EX1_091");
		}

		[Fact]
		public void Unregistered_VAN_EX1_093()
		{
			AssertAliasPlayable("VAN_EX1_093", "EX1_093");
		}

		[Fact]
		public void Unregistered_VAN_EX1_095()
		{
			AssertAliasPlayable("VAN_EX1_095", "EX1_095");
		}

		[Fact]
		public void Unregistered_VAN_EX1_096()
		{
			AssertAliasPlayable("VAN_EX1_096", "EX1_096");
		}

		[Fact]
		public void Unregistered_VAN_EX1_097()
		{
			AssertAliasPlayable("VAN_EX1_097", "EX1_097");
		}

		[Fact]
		public void Unregistered_VAN_EX1_100()
		{
			AssertAliasPlayable("VAN_EX1_100", "EX1_100");
		}

		[Fact]
		public void Unregistered_VAN_EX1_102()
		{
			AssertAliasPlayable("VAN_EX1_102", "EX1_102");
		}

		[Fact]
		public void Unregistered_VAN_EX1_105()
		{
			AssertAliasPlayable("VAN_EX1_105", "EX1_105");
		}

		[Fact]
		public void Unregistered_VAN_EX1_116()
		{
			AssertAliasPlayable("VAN_EX1_116", "EX1_116");
		}

		[Fact]
		public void Unregistered_VAN_EX1_124()
		{
			AssertAliasPlayable("VAN_EX1_124", "EX1_124");
		}

		[Fact]
		public void Unregistered_VAN_EX1_126()
		{
			AssertAliasPlayable("VAN_EX1_126", "EX1_126");
		}

		[Fact]
		public void Unregistered_VAN_EX1_128()
		{
			AssertAliasPlayable("VAN_EX1_128", "EX1_128");
		}

		[Fact]
		public void Unregistered_VAN_EX1_129()
		{
			AssertAliasPlayable("VAN_EX1_129", "EX1_129");
		}

		[Fact]
		public void Unregistered_VAN_EX1_130()
		{
			AssertAliasPlayable("VAN_EX1_130", "EX1_130");
		}

		[Fact]
		public void Unregistered_VAN_EX1_131()
		{
			AssertAliasPlayable("VAN_EX1_131", "EX1_131");
		}

		[Fact]
		public void Unregistered_VAN_EX1_132()
		{
			AssertAliasPlayable("VAN_EX1_132", "EX1_132");
		}

		[Fact]
		public void Unregistered_VAN_EX1_133()
		{
			AssertAliasPlayable("VAN_EX1_133", "EX1_133");
		}

		[Fact]
		public void Unregistered_VAN_EX1_136()
		{
			AssertAliasPlayable("VAN_EX1_136", "EX1_136");
		}

		[Fact]
		public void Unregistered_VAN_EX1_137()
		{
			AssertAliasPlayable("VAN_EX1_137", "EX1_137");
		}

		[Fact]
		public void Unregistered_VAN_EX1_144()
		{
			AssertAliasPlayable("VAN_EX1_144", "EX1_144");
		}

		[Fact]
		public void Unregistered_VAN_EX1_154()
		{
			AssertAliasPlayable("VAN_EX1_154", "EX1_154");
		}

		[Fact]
		public void Unregistered_VAN_EX1_155()
		{
			AssertAliasPlayable("VAN_EX1_155", "EX1_155");
		}

		[Fact]
		public void Unregistered_VAN_EX1_158()
		{
			AssertAliasPlayable("VAN_EX1_158", "EX1_158");
		}

		[Fact]
		public void Unregistered_VAN_EX1_160()
		{
			AssertAliasPlayable("VAN_EX1_160", "EX1_160");
		}

		[Fact]
		public void Unregistered_VAN_EX1_161()
		{
			AssertAliasPlayable("VAN_EX1_161", "EX1_161");
		}

		[Fact]
		public void Unregistered_VAN_EX1_162()
		{
			AssertAliasPlayable("VAN_EX1_162", "EX1_162");
		}

		[Fact]
		public void Unregistered_VAN_EX1_164()
		{
			AssertAliasPlayable("VAN_EX1_164", "EX1_164");
		}

		[Fact]
		public void Unregistered_VAN_EX1_166()
		{
			AssertAliasPlayable("VAN_EX1_166", "EX1_166");
		}

		[Fact]
		public void Unregistered_VAN_EX1_173()
		{
			AssertAliasPlayable("VAN_EX1_173", "EX1_173");
		}

		[Fact]
		public void Unregistered_VAN_EX1_178()
		{
			AssertAliasPlayable("VAN_EX1_178", "EX1_178");
		}

		[Fact]
		public void Unregistered_VAN_EX1_238()
		{
			AssertAliasPlayable("VAN_EX1_238", "EX1_238");
		}

		[Fact]
		public void Unregistered_VAN_EX1_241()
		{
			AssertAliasPlayable("VAN_EX1_241", "EX1_241");
		}

		[Fact]
		public void Unregistered_VAN_EX1_244()
		{
			AssertAliasPlayable("VAN_EX1_244", "EX1_244");
		}

		[Fact]
		public void Unregistered_VAN_EX1_245()
		{
			AssertAliasPlayable("VAN_EX1_245", "EX1_245");
		}

		[Fact]
		public void Unregistered_VAN_EX1_246()
		{
			AssertAliasPlayable("VAN_EX1_246", "EX1_246");
		}

		[Fact]
		public void Unregistered_VAN_EX1_249()
		{
			AssertAliasPlayable("VAN_EX1_249", "EX1_249");
		}

		[Fact]
		public void Unregistered_VAN_EX1_251()
		{
			AssertAliasPlayable("VAN_EX1_251", "EX1_251");
		}

		[Fact]
		public void Unregistered_VAN_EX1_274()
		{
			AssertAliasPlayable("VAN_EX1_274", "EX1_274");
		}

		[Fact]
		public void Unregistered_VAN_EX1_275()
		{
			AssertAliasPlayable("VAN_EX1_275", "EX1_275");
		}

		[Fact]
		public void Unregistered_VAN_EX1_278()
		{
			AssertAliasPlayable("VAN_EX1_278", "EX1_278");
		}

		[Fact]
		public void Unregistered_VAN_EX1_279()
		{
			AssertAliasPlayable("VAN_EX1_279", "EX1_279");
		}

		[Fact]
		public void Unregistered_VAN_EX1_283()
		{
			AssertAliasPlayable("VAN_EX1_283", "EX1_283");
		}

		[Fact]
		public void Unregistered_VAN_EX1_284()
		{
			AssertAliasPlayable("VAN_EX1_284", "EX1_284");
		}

		[Fact]
		public void Unregistered_VAN_EX1_287()
		{
			AssertAliasPlayable("VAN_EX1_287", "EX1_287");
		}

		[Fact]
		public void Unregistered_VAN_EX1_295()
		{
			AssertAliasPlayable("VAN_EX1_295", "EX1_295");
		}

		[Fact]
		public void Unregistered_VAN_EX1_298()
		{
			AssertAliasPlayable("VAN_EX1_298", "EX1_298");
		}

		[Fact]
		public void Unregistered_VAN_EX1_301()
		{
			AssertAliasPlayable("VAN_EX1_301", "EX1_301");
		}

		[Fact]
		public void Unregistered_VAN_EX1_302()
		{
			AssertAliasPlayable("VAN_EX1_302", "EX1_302");
		}

		[Fact]
		public void Unregistered_VAN_EX1_303()
		{
			AssertAliasPlayable("VAN_EX1_303", "EX1_303");
		}

		[Fact]
		public void Unregistered_VAN_EX1_304()
		{
			AssertAliasPlayable("VAN_EX1_304", "EX1_304");
		}

		[Fact]
		public void Unregistered_VAN_EX1_306()
		{
			AssertAliasPlayable("VAN_EX1_306", "EX1_306");
		}

		[Fact]
		public void Unregistered_VAN_EX1_308()
		{
			AssertAliasPlayable("VAN_EX1_308", "EX1_308");
		}

		[Fact]
		public void Unregistered_VAN_EX1_309()
		{
			AssertAliasPlayable("VAN_EX1_309", "EX1_309");
		}

		[Fact]
		public void Unregistered_VAN_EX1_310()
		{
			AssertAliasPlayable("VAN_EX1_310", "EX1_310");
		}

		[Fact]
		public void Unregistered_VAN_EX1_313()
		{
			AssertAliasPlayable("VAN_EX1_313", "EX1_313");
		}

		[Fact]
		public void Unregistered_VAN_EX1_315()
		{
			AssertAliasPlayable("VAN_EX1_315", "EX1_315");
		}

		[Fact]
		public void Unregistered_VAN_EX1_316()
		{
			AssertAliasPlayable("VAN_EX1_316", "EX1_316");
		}

		[Fact]
		public void Unregistered_VAN_EX1_317()
		{
			AssertAliasPlayable("VAN_EX1_317", "EX1_317");
		}

		[Fact]
		public void Unregistered_VAN_EX1_319()
		{
			AssertAliasPlayable("VAN_EX1_319", "EX1_319");
		}

		[Fact]
		public void Unregistered_VAN_EX1_320()
		{
			AssertAliasPlayable("VAN_EX1_320", "EX1_320");
		}

		[Fact]
		public void Unregistered_VAN_EX1_332()
		{
			AssertAliasPlayable("VAN_EX1_332", "EX1_332");
		}

		[Fact]
		public void Unregistered_VAN_EX1_334()
		{
			AssertAliasPlayable("VAN_EX1_334", "EX1_334");
		}

		[Fact]
		public void Unregistered_VAN_EX1_335()
		{
			AssertAliasPlayable("VAN_EX1_335", "EX1_335");
		}

		[Fact]
		public void Unregistered_VAN_EX1_339()
		{
			AssertAliasPlayable("VAN_EX1_339", "EX1_339");
		}

		[Fact]
		public void Unregistered_VAN_EX1_341()
		{
			AssertAliasPlayable("VAN_EX1_341", "EX1_341");
		}

		[Fact]
		public void Unregistered_VAN_EX1_345()
		{
			AssertAliasPlayable("VAN_EX1_345", "EX1_345");
		}

		[Fact]
		public void Unregistered_VAN_EX1_349()
		{
			AssertAliasPlayable("VAN_EX1_349", "EX1_349");
		}

		[Fact]
		public void Unregistered_VAN_EX1_350()
		{
			AssertAliasPlayable("VAN_EX1_350", "EX1_350");
		}

		[Fact]
		public void Unregistered_VAN_EX1_354()
		{
			AssertAliasPlayable("VAN_EX1_354", "EX1_354");
		}

		[Fact]
		public void Unregistered_VAN_EX1_355()
		{
			AssertAliasPlayable("VAN_EX1_355", "EX1_355");
		}

		[Fact]
		public void Unregistered_VAN_EX1_360()
		{
			AssertAliasPlayable("VAN_EX1_360", "EX1_360");
		}

		[Fact]
		public void Unregistered_VAN_EX1_362()
		{
			AssertAliasPlayable("VAN_EX1_362", "EX1_362");
		}

		[Fact]
		public void Unregistered_VAN_EX1_363()
		{
			AssertAliasPlayable("VAN_EX1_363", "EX1_363");
		}

		[Fact]
		public void Unregistered_VAN_EX1_366()
		{
			AssertAliasPlayable("VAN_EX1_366", "EX1_366");
		}

		[Fact]
		public void Unregistered_VAN_EX1_371()
		{
			AssertAliasPlayable("VAN_EX1_371", "EX1_371");
		}

		[Fact]
		public void Unregistered_VAN_EX1_379()
		{
			AssertAliasPlayable("VAN_EX1_379", "EX1_379");
		}

		[Fact]
		public void Unregistered_VAN_EX1_382()
		{
			AssertAliasPlayable("VAN_EX1_382", "EX1_382");
		}

		[Fact]
		public void Unregistered_VAN_EX1_383()
		{
			AssertAliasPlayable("VAN_EX1_383", "EX1_383");
		}

		[Fact]
		public void Unregistered_VAN_EX1_391()
		{
			AssertAliasPlayable("VAN_EX1_391", "EX1_391");
		}

		[Fact]
		public void Unregistered_VAN_EX1_392()
		{
			AssertAliasPlayable("VAN_EX1_392", "EX1_392");
		}

		[Fact]
		public void Unregistered_VAN_EX1_398()
		{
			AssertAliasPlayable("VAN_EX1_398", "EX1_398");
		}

		[Fact]
		public void Unregistered_VAN_EX1_399()
		{
			AssertAliasPlayable("VAN_EX1_399", "EX1_399");
		}

		[Fact]
		public void Unregistered_VAN_EX1_400()
		{
			AssertAliasPlayable("VAN_EX1_400", "EX1_400");
		}

		[Fact]
		public void Unregistered_VAN_EX1_402()
		{
			AssertAliasPlayable("VAN_EX1_402", "EX1_402");
		}

		[Fact]
		public void Unregistered_VAN_EX1_407()
		{
			AssertAliasPlayable("VAN_EX1_407", "EX1_407");
		}

		[Fact]
		public void Unregistered_VAN_EX1_408()
		{
			AssertAliasPlayable("VAN_EX1_408", "EX1_408");
		}

		[Fact]
		public void Unregistered_VAN_EX1_409()
		{
			AssertAliasPlayable("VAN_EX1_409", "EX1_409");
		}

		[Fact]
		public void Unregistered_VAN_EX1_410()
		{
			AssertAliasPlayable("VAN_EX1_410", "EX1_410");
		}

		[Fact]
		public void Unregistered_VAN_EX1_411()
		{
			AssertAliasPlayable("VAN_EX1_411", "EX1_411");
		}

		[Fact]
		public void Unregistered_VAN_EX1_506()
		{
			AssertAliasPlayable("VAN_EX1_506", "EX1_506");
		}

		[Fact]
		public void Unregistered_VAN_EX1_531()
		{
			AssertAliasPlayable("VAN_EX1_531", "EX1_531");
		}

		[Fact]
		public void Unregistered_VAN_EX1_533()
		{
			AssertAliasPlayable("VAN_EX1_533", "EX1_533");
		}

		[Fact]
		public void Unregistered_VAN_EX1_534()
		{
			AssertAliasPlayable("VAN_EX1_534", "EX1_534");
		}

		[Fact]
		public void Unregistered_VAN_EX1_537()
		{
			AssertAliasPlayable("VAN_EX1_537", "EX1_537");
		}

		[Fact]
		public void Unregistered_VAN_EX1_538()
		{
			AssertAliasPlayable("VAN_EX1_538", "EX1_538");
		}

		[Fact]
		public void Unregistered_VAN_EX1_539()
		{
			AssertAliasPlayable("VAN_EX1_539", "EX1_539");
		}

		[Fact]
		public void Unregistered_VAN_EX1_544()
		{
			AssertAliasPlayable("VAN_EX1_544", "EX1_544");
		}

		[Fact]
		public void Unregistered_VAN_EX1_554()
		{
			AssertAliasPlayable("VAN_EX1_554", "EX1_554");
		}

		[Fact]
		public void Unregistered_VAN_EX1_556()
		{
			AssertAliasPlayable("VAN_EX1_556", "EX1_556");
		}

		[Fact]
		public void Unregistered_VAN_EX1_557()
		{
			AssertAliasPlayable("VAN_EX1_557", "EX1_557");
		}

		[Fact]
		public void Unregistered_VAN_EX1_558()
		{
			AssertAliasPlayable("VAN_EX1_558", "EX1_558");
		}

		[Fact]
		public void Unregistered_VAN_EX1_559()
		{
			AssertAliasPlayable("VAN_EX1_559", "EX1_559");
		}

		[Fact]
		public void Unregistered_VAN_EX1_560()
		{
			AssertAliasPlayable("VAN_EX1_560", "EX1_560");
		}

		[Fact]
		public void Unregistered_VAN_EX1_561()
		{
			AssertAliasPlayable("VAN_EX1_561", "EX1_561");
		}

		[Fact]
		public void Unregistered_VAN_EX1_562()
		{
			AssertAliasPlayable("VAN_EX1_562", "EX1_562");
		}

		[Fact]
		public void Unregistered_VAN_EX1_564()
		{
			AssertAliasPlayable("VAN_EX1_564", "EX1_564");
		}

		[Fact]
		public void Unregistered_VAN_EX1_565()
		{
			AssertAliasPlayable("VAN_EX1_565", "EX1_565");
		}

		[Fact]
		public void Unregistered_VAN_EX1_570()
		{
			AssertAliasPlayable("VAN_EX1_570", "EX1_570");
		}

		[Fact]
		public void Unregistered_VAN_EX1_573()
		{
			AssertAliasPlayable("VAN_EX1_573", "EX1_573");
		}

		[Fact]
		public void Unregistered_VAN_EX1_575()
		{
			AssertAliasPlayable("VAN_EX1_575", "EX1_575");
		}

		[Fact]
		public void Unregistered_VAN_EX1_577()
		{
			AssertAliasPlayable("VAN_EX1_577", "EX1_577");
		}

		[Fact]
		public void Unregistered_VAN_EX1_578()
		{
			AssertAliasPlayable("VAN_EX1_578", "EX1_578");
		}

		[Fact]
		public void Unregistered_VAN_EX1_581()
		{
			AssertAliasPlayable("VAN_EX1_581", "EX1_581");
		}

		[Fact]
		public void Unregistered_VAN_EX1_583()
		{
			AssertAliasPlayable("VAN_EX1_583", "EX1_583");
		}

		[Fact]
		public void Unregistered_VAN_EX1_584()
		{
			AssertAliasPlayable("VAN_EX1_584", "EX1_584");
		}

		[Fact]
		public void Unregistered_VAN_EX1_586()
		{
			AssertAliasPlayable("VAN_EX1_586", "EX1_586");
		}

		[Fact]
		public void Unregistered_VAN_EX1_587()
		{
			AssertAliasPlayable("VAN_EX1_587", "EX1_587");
		}

		[Fact]
		public void Unregistered_VAN_EX1_590()
		{
			AssertAliasPlayable("VAN_EX1_590", "EX1_590");
		}

		[Fact]
		public void Unregistered_VAN_EX1_591()
		{
			AssertAliasPlayable("VAN_EX1_591", "EX1_591");
		}

		[Fact]
		public void Unregistered_VAN_EX1_593()
		{
			AssertAliasPlayable("VAN_EX1_593", "EX1_593");
		}

		[Fact]
		public void Unregistered_VAN_EX1_594()
		{
			AssertAliasPlayable("VAN_EX1_594", "EX1_594");
		}

		[Fact]
		public void Unregistered_VAN_EX1_595()
		{
			AssertAliasPlayable("VAN_EX1_595", "EX1_595");
		}

		[Fact]
		public void Unregistered_VAN_EX1_596()
		{
			AssertAliasPlayable("VAN_EX1_596", "EX1_596");
		}

		[Fact]
		public void Unregistered_VAN_EX1_597()
		{
			AssertAliasPlayable("VAN_EX1_597", "EX1_597");
		}

		[Fact]
		public void Unregistered_VAN_EX1_603()
		{
			AssertAliasPlayable("VAN_EX1_603", "EX1_603");
		}

		[Fact]
		public void Unregistered_VAN_EX1_604()
		{
			AssertAliasPlayable("VAN_EX1_604", "EX1_604");
		}

		[Fact]
		public void Unregistered_VAN_EX1_606()
		{
			AssertAliasPlayable("VAN_EX1_606", "EX1_606");
		}

		[Fact]
		public void Unregistered_VAN_EX1_607()
		{
			AssertAliasPlayable("VAN_EX1_607", "EX1_607");
		}

		[Fact]
		public void Unregistered_VAN_EX1_610()
		{
			AssertAliasPlayable("VAN_EX1_610", "EX1_610");
		}

		[Fact]
		public void Unregistered_VAN_EX1_611()
		{
			AssertAliasPlayable("VAN_EX1_611", "EX1_611");
		}

		[Fact]
		public void Unregistered_VAN_EX1_612()
		{
			AssertAliasPlayable("VAN_EX1_612", "EX1_612");
		}

		[Fact]
		public void Unregistered_VAN_EX1_616()
		{
			AssertAliasPlayable("VAN_EX1_616", "EX1_616");
		}

		[Fact]
		public void Unregistered_VAN_EX1_617()
		{
			AssertAliasPlayable("VAN_EX1_617", "EX1_617");
		}

		[Fact]
		public void Unregistered_VAN_EX1_619()
		{
			AssertAliasPlayable("VAN_EX1_619", "EX1_619");
		}

		[Fact]
		public void Unregistered_VAN_EX1_621()
		{
			AssertAliasPlayable("VAN_EX1_621", "EX1_621");
		}

		[Fact]
		public void Unregistered_VAN_EX1_622()
		{
			AssertAliasPlayable("VAN_EX1_622", "EX1_622");
		}

		[Fact]
		public void Unregistered_VAN_EX1_623()
		{
			AssertAliasPlayable("VAN_EX1_623", "EX1_623");
		}

		[Fact]
		public void Unregistered_VAN_EX1_624()
		{
			AssertAliasPlayable("VAN_EX1_624", "EX1_624");
		}

		[Fact]
		public void Unregistered_VAN_EX1_626()
		{
			AssertAliasPlayable("VAN_EX1_626", "EX1_626");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_004()
		{
			AssertAliasPlayable("VAN_NEW1_004", "NEW1_004");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_005()
		{
			AssertAliasPlayable("VAN_NEW1_005", "NEW1_005");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_007()
		{
			AssertAliasPlayable("VAN_NEW1_007", "NEW1_007");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_012()
		{
			AssertAliasPlayable("VAN_NEW1_012", "NEW1_012");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_017()
		{
			AssertAliasPlayable("VAN_NEW1_017", "NEW1_017");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_018()
		{
			AssertAliasPlayable("VAN_NEW1_018", "NEW1_018");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_019()
		{
			AssertAliasPlayable("VAN_NEW1_019", "NEW1_019");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_020()
		{
			AssertAliasPlayable("VAN_NEW1_020", "NEW1_020");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_021()
		{
			AssertAliasPlayable("VAN_NEW1_021", "NEW1_021");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_022()
		{
			AssertAliasPlayable("VAN_NEW1_022", "NEW1_022");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_024()
		{
			AssertAliasPlayable("VAN_NEW1_024", "NEW1_024");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_025()
		{
			AssertAliasPlayable("VAN_NEW1_025", "NEW1_025");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_026()
		{
			AssertAliasPlayable("VAN_NEW1_026", "NEW1_026");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_027()
		{
			AssertAliasPlayable("VAN_NEW1_027", "NEW1_027");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_029()
		{
			AssertAliasPlayable("VAN_NEW1_029", "NEW1_029");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_030()
		{
			AssertAliasPlayable("VAN_NEW1_030", "NEW1_030");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_031()
		{
			AssertAliasPlayable("VAN_NEW1_031", "NEW1_031");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_036()
		{
			AssertAliasPlayable("VAN_NEW1_036", "NEW1_036");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_037()
		{
			AssertAliasPlayable("VAN_NEW1_037", "NEW1_037");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_038()
		{
			AssertAliasPlayable("VAN_NEW1_038", "NEW1_038");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_040()
		{
			AssertAliasPlayable("VAN_NEW1_040", "NEW1_040");
		}

		[Fact]
		public void Unregistered_VAN_NEW1_041()
		{
			AssertAliasPlayable("VAN_NEW1_041", "NEW1_041");
		}

		[Fact]
		public void Unregistered_VAN_tt_004()
		{
			AssertAliasPlayable("VAN_tt_004", "tt_004");
		}

		[Fact]
		public void Unregistered_VAN_tt_010()
		{
			AssertAliasPlayable("VAN_tt_010", "tt_010");
		}

		[Fact]
		public void Unregistered_WON_003()
		{
			AssertAliasPlayable("WON_003", "AT_041");
		}

		[Fact]
		public void Unregistered_WON_009()
		{
			AssertAliasPlayable("WON_009", "OG_313");
		}

		[Fact]
		public void Unregistered_WON_010()
		{
			AssertAliasPlayable("WON_010", "OG_188");
		}

		[Fact]
		public void Unregistered_WON_011()
		{
			AssertAliasPlayable("WON_011", "GVG_035");
		}

		[Fact]
		public void Unregistered_WON_012()
		{
			AssertAliasPlayable("WON_012", "AT_045");
		}

		[Fact]
		public void Unregistered_WON_018()
		{
			AssertAliasPlayable("WON_018", "EX1_609");
		}

		[Fact]
		public void Unregistered_WON_021()
		{
			AssertAliasPlayable("WON_021", "AT_062");
		}

		[Fact]
		public void Unregistered_WON_022()
		{
			AssertAliasPlayable("WON_022", "LOE_105");
		}

		[Fact]
		public void Unregistered_WON_023()
		{
			AssertAliasPlayable("WON_023", "AT_061");
		}

		[Fact]
		public void Unregistered_WON_024()
		{
			AssertAliasPlayable("WON_024", "AT_063");
		}

		[Fact]
		public void Unregistered_WON_025()
		{
			AssertAliasPlayable("WON_025", "AT_063t");
		}

		[Fact]
		public void Unregistered_WON_029()
		{
			AssertAliasPlayable("WON_029", "AT_006");
		}

		[Fact]
		public void Unregistered_WON_031()
		{
			AssertAliasPlayable("WON_031", "NEW1_012");
		}

		[Fact]
		public void Unregistered_WON_035()
		{
			AssertAliasPlayable("WON_035", "GVG_004");
		}

		[Fact]
		public void Unregistered_WON_036()
		{
			AssertAliasPlayable("WON_036", "OG_087");
		}

		[Fact]
		public void Unregistered_WON_037()
		{
			AssertAliasPlayable("WON_037", "OG_090");
		}

		[Fact]
		public void Unregistered_WON_038()
		{
			AssertAliasPlayable("WON_038", "GVG_007");
		}

		[Fact]
		public void Unregistered_WON_045()
		{
			AssertAliasPlayable("WON_045", "KAR_057");
		}

		[Fact]
		public void Unregistered_WON_046()
		{
			AssertAliasPlayable("WON_046", "CFM_639");
		}

		[Fact]
		public void Unregistered_WON_048()
		{
			AssertAliasPlayable("WON_048", "EX1_354");
		}

		[Fact]
		public void Unregistered_WON_049()
		{
			AssertAliasPlayable("WON_049", "AT_078");
		}

		[Fact]
		public void Unregistered_WON_056()
		{
			AssertAliasPlayable("WON_056", "LOE_006");
		}

		[Fact]
		public void Unregistered_WON_057()
		{
			AssertAliasPlayable("WON_057", "KAR_204");
		}

		[Fact]
		public void Unregistered_WON_058()
		{
			AssertAliasPlayable("WON_058", "AT_012");
		}

		[Fact]
		public void Unregistered_WON_061()
		{
			AssertAliasPlayable("WON_061", "AT_014");
		}

		[Fact]
		public void Unregistered_WON_062()
		{
			AssertAliasPlayable("WON_062", "GVG_009");
		}

		[Fact]
		public void Unregistered_WON_063()
		{
			AssertAliasPlayable("WON_063", "AT_018");
		}

		[Fact]
		public void Unregistered_WON_067()
		{
			AssertAliasPlayable("WON_067", "CFM_691");
		}

		[Fact]
		public void Unregistered_WON_070()
		{
			AssertAliasPlayable("WON_070", "CFM_690");
		}

		[Fact]
		public void Unregistered_WON_071()
		{
			AssertAliasPlayable("WON_071", "AT_033");
		}

		[Fact]
		public void Unregistered_WON_073()
		{
			AssertAliasPlayable("WON_073", "BRM_008");
		}

		[Fact]
		public void Unregistered_WON_075()
		{
			AssertAliasPlayable("WON_075", "OG_282");
		}

		[Fact]
		public void Unregistered_WON_076()
		{
			Card card = Cards.FromId("WON_076");
			Assert.True(card.Collectible);
			Assert.True(card.Implemented);
			var summon = Assert.IsType<SummonTask>(card.Power.DeathrattleTask);
			Assert.Equal("WON_076t", summon.Card.Id);
			PlayThroughLegalOptions(card);
		}

		[Fact]
		public void Unregistered_WON_081()
		{
			AssertAliasPlayable("WON_081", "AT_046");
		}

		[Fact]
		public void Unregistered_WON_082()
		{
			AssertAliasPlayable("WON_082", "CFM_707");
		}

		[Fact]
		public void Unregistered_WON_083()
		{
			AssertAliasPlayable("WON_083", "KAR_021");
		}

		[Fact]
		public void Unregistered_WON_084()
		{
			AssertAliasPlayable("WON_084", "CFM_312");
		}

		[Fact]
		public void Unregistered_WON_085()
		{
			AssertAliasPlayable("WON_085", "AT_049");
		}

		[Fact]
		public void Unregistered_WON_086()
		{
			AssertAliasPlayable("WON_086", "CFM_310");
		}

		[Fact]
		public void Unregistered_WON_093()
		{
			AssertAliasPlayable("WON_093", "AT_024");
		}

		[Fact]
		public void Unregistered_WON_095()
		{
			AssertAliasPlayable("WON_095", "GVG_015");
		}

		[Fact]
		public void Unregistered_WON_099()
		{
			AssertAliasPlayable("WON_099", "AT_021");
		}

		[Fact]
		public void Unregistered_WON_100()
		{
			AssertAliasPlayable("WON_100", "AT_025");
		}

		[Fact]
		public void Unregistered_WON_105()
		{
			AssertAliasPlayable("WON_105", "OG_121");
		}

		[Fact]
		public void Unregistered_WON_108()
		{
			AssertAliasPlayable("WON_108", "CFM_754");
		}

		[Fact]
		public void Unregistered_WON_110()
		{
			AssertAliasPlayable("WON_110", "CFM_752");
		}

		[Fact]
		public void Unregistered_WON_111()
		{
			AssertAliasPlayable("WON_111", "OG_301");
		}

		[Fact]
		public void Unregistered_WON_114()
		{
			AssertAliasPlayable("WON_114", "GVG_056");
		}

		[Fact]
		public void Unregistered_WON_117()
		{
			AssertAliasPlayable("WON_117", "CFM_643");
		}

		[Fact]
		public void Unregistered_WON_118()
		{
			AssertAliasPlayable("WON_118", "CFM_715");
		}

		[Fact]
		public void Unregistered_WON_124()
		{
			AssertAliasPlayable("WON_124", "OG_284");
		}

		[Fact]
		public void Unregistered_WON_125()
		{
			AssertAliasPlayable("WON_125", "OG_283");
		}

		[Fact]
		public void Unregistered_WON_127()
		{
			AssertAliasPlayable("WON_127", "OG_162");
		}

		[Fact]
		public void Unregistered_WON_128()
		{
			AssertAliasPlayable("WON_128", "FP1_012");
		}

		[Fact]
		public void Unregistered_WON_130()
		{
			AssertAliasPlayable("WON_130", "CFM_649");
		}

		[Fact]
		public void Unregistered_WON_131()
		{
			AssertAliasPlayable("WON_131", "OG_321");
		}

		[Fact]
		public void Unregistered_WON_133()
		{
			AssertAliasPlayable("WON_133", "BRM_028");
		}

		[Fact]
		public void Unregistered_WON_134()
		{
			AssertAliasPlayable("WON_134", "OG_131");
		}

		[Fact]
		public void Unregistered_WON_135()
		{
			AssertAliasPlayable("WON_135", "OG_280");
		}

		[Fact]
		public void Unregistered_WON_136()
		{
			AssertAliasPlayable("WON_136", "CFM_902");
		}

		[Fact]
		public void Unregistered_WON_137()
		{
			AssertAliasPlayable("WON_137", "CFM_685");
		}

		[Fact]
		public void Unregistered_WON_300()
		{
			AssertAliasPlayable("WON_300", "CFM_816");
		}

		[Fact]
		public void Unregistered_WON_303()
		{
			AssertAliasPlayable("WON_303", "CFM_343");
		}

		[Fact]
		public void Unregistered_WON_304()
		{
			AssertAliasPlayable("WON_304", "OG_293");
		}

		[Fact]
		public void Unregistered_WON_305()
		{
			AssertAliasPlayable("WON_305", "KAR_065");
		}

		[Fact]
		public void Unregistered_WON_306()
		{
			AssertAliasPlayable("WON_306", "GVG_073");
		}

		[Fact]
		public void Unregistered_WON_307()
		{
			AssertAliasPlayable("WON_307", "CFM_336");
		}

		[Fact]
		public void Unregistered_WON_308()
		{
			AssertAliasPlayable("WON_308", "CFM_760");
		}

		[Fact]
		public void Unregistered_WON_309()
		{
			AssertAliasPlayable("WON_309", "KAR_077");
		}

		[Fact]
		public void Unregistered_WON_310()
		{
			AssertAliasPlayable("WON_310", "OG_310");
		}

		[Fact]
		public void Unregistered_WON_311()
		{
			AssertAliasPlayable("WON_311", "LOE_017");
		}

		[Fact]
		public void Unregistered_WON_313()
		{
			AssertAliasPlayable("WON_313", "OG_334");
		}

		[Fact]
		public void Unregistered_WON_314()
		{
			AssertAliasPlayable("WON_314", "GVG_011");
		}

		[Fact]
		public void Unregistered_WON_315()
		{
			AssertAliasPlayable("WON_315", "OG_234");
		}

		[Fact]
		public void Unregistered_WON_316()
		{
			AssertAliasPlayable("WON_316", "AT_028");
		}

		[Fact]
		public void Unregistered_WON_317()
		{
			AssertAliasPlayable("WON_317", "OG_330");
		}

		[Fact]
		public void Unregistered_WON_320()
		{
			AssertAliasPlayable("WON_320", "AT_048");
		}

		[Fact]
		public void Unregistered_WON_321()
		{
			AssertAliasPlayable("WON_321", "AT_050");
		}

		[Fact]
		public void Unregistered_WON_322()
		{
			AssertAliasPlayable("WON_322", "OG_302");
		}

		[Fact]
		public void Unregistered_WON_323()
		{
			AssertAliasPlayable("WON_323", "EX1_320");
		}

		[Fact]
		public void Unregistered_WON_324()
		{
			AssertAliasPlayable("WON_324", "CFM_750");
		}

		[Fact]
		public void Unregistered_WON_326()
		{
			AssertAliasPlayable("WON_326", "CFM_631");
		}

		[Fact]
		public void Unregistered_WON_328()
		{
			AssertAliasPlayable("WON_328", "AT_090");
		}

		[Fact]
		public void Unregistered_WON_329()
		{
			AssertAliasPlayable("WON_329", "BRM_034");
		}

		[Fact]
		public void Unregistered_WON_330()
		{
			AssertAliasPlayable("WON_330", "OG_295");
		}

		[Fact]
		public void Unregistered_WON_331()
		{
			AssertAliasPlayable("WON_331", "CFM_321");
		}

		[Fact]
		public void Unregistered_WON_332()
		{
			AssertAliasPlayable("WON_332", "CFM_852");
		}

		[Fact]
		public void Unregistered_WON_333()
		{
			AssertAliasPlayable("WON_333", "OG_311");
		}

		[Fact]
		public void Unregistered_WON_335()
		{
			AssertAliasPlayable("WON_335", "FP1_025");
		}

		[Fact]
		public void Unregistered_WON_336()
		{
			AssertAliasPlayable("WON_336", "OG_209");
		}

		[Fact]
		public void Unregistered_WON_337()
		{
			AssertAliasPlayable("WON_337", "KAR_091");
		}

		[Fact]
		public void Unregistered_WON_338()
		{
			AssertAliasPlayable("WON_338", "BRM_016");
		}

		[Fact]
		public void Unregistered_WON_339()
		{
			AssertAliasPlayable("WON_339", "CFM_756");
		}

		[Fact]
		public void Unregistered_WON_340()
		{
			AssertAliasPlayable("WON_340", "LOE_012");
		}

		[Fact]
		public void Unregistered_WON_341()
		{
			AssertAliasPlayable("WON_341", "AT_001");
		}

		[Fact]
		public void Unregistered_WON_342()
		{
			AssertAliasPlayable("WON_342", "AT_015");
		}

		[Fact]
		public void Unregistered_WON_344()
		{
			AssertAliasPlayable("WON_344", "AT_007");
		}

		[Fact]
		public void Unregistered_WON_347()
		{
			AssertAliasPlayable("WON_347", "CFM_334");
		}

		[Fact]
		public void Unregistered_WON_350()
		{
			AssertAliasPlayable("WON_350", "CFM_940");
		}

		[Fact]
		public void Unregistered_WON_351()
		{
			AssertAliasPlayable("WON_351", "CFM_325");
		}

		[Fact]
		public void Unregistered_WON_357()
		{
			AssertAliasPlayable("WON_357", "EX1_007");
		}

		[Fact]
		public void Unregistered_BT_701()
		{
			AssertNativePlayable(
				"BT_701",
				56377,
				"Spymistress",
				"<b>Stealth</b>",
				(CardSet)2000,
				CardClass.ROGUE,
				Rarity.COMMON,
				CardType.MINION,
				1,
				3,
				1,
				Race.INVALID,
				new GameTag[] { GameTag.STEALTH }
			);
		}

		[Fact]
		public void Unregistered_CORE_GVG_085()
		{
			AssertNativePlayable(
				"CORE_GVG_085",
				69718,
				"Annoy-o-Tron",
				"<b>Taunt</b>\n<b>Divine Shield</b>",
				CardSet.CORE,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				CardType.MINION,
				2,
				1,
				2,
				Race.MECHANICAL,
				new GameTag[] { GameTag.DIVINE_SHIELD, GameTag.TAUNT }
			);
		}

		[Fact]
		public void Unregistered_CORE_ICC_038()
		{
			AssertNativePlayable(
				"CORE_ICC_038",
				69705,
				"Righteous Protector",
				"<b>Taunt</b>\n<b>Divine Shield</b>",
				CardSet.CORE,
				CardClass.PALADIN,
				Rarity.COMMON,
				CardType.MINION,
				1,
				1,
				1,
				Race.INVALID,
				new GameTag[] { GameTag.DIVINE_SHIELD, GameTag.TAUNT }
			);
		}

		[Fact]
		public void Unregistered_CS3_030()
		{
			AssertNativePlayable(
				"CS3_030",
				89150,
				"Warsong Outrider",
				"<b>Rush</b>",
				CardSet.CORE,
				CardClass.WARRIOR,
				Rarity.COMMON,
				CardType.MINION,
				4,
				5,
				4,
				Race.INVALID,
				new GameTag[] { GameTag.RUSH }
			);
		}

		[Fact]
		public void Unregistered_DMF_044()
		{
			AssertNativePlayable(
				"DMF_044",
				60916,
				"Rock Rager",
				"<b>Taunt</b>",
				(CardSet)2001,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				CardType.MINION,
				2,
				5,
				1,
				Race.ELEMENTAL,
				new GameTag[] { GameTag.TAUNT }
			);
		}

		[Fact]
		public void Unregistered_DMF_059()
		{
			AssertNativePlayable(
				"DMF_059",
				61460,
				"Fizzy Elemental",
				"<b>Rush</b>\n<b>Taunt</b>",
				(CardSet)2001,
				CardClass.DRUID,
				Rarity.RARE,
				CardType.MINION,
				9,
				10,
				10,
				Race.ELEMENTAL,
				new GameTag[] { GameTag.RUSH, GameTag.TAUNT }
			);
		}

		[Fact]
		public void Unregistered_DMF_114()
		{
			AssertNativePlayable(
				"DMF_114",
				61206,
				"Midway Maniac",
				"<b>Taunt</b>",
				(CardSet)2001,
				CardClass.WARLOCK,
				Rarity.COMMON,
				CardType.MINION,
				2,
				1,
				5,
				Race.DEMON,
				new GameTag[] { GameTag.TAUNT }
			);
		}

		[Fact]
		public void Unregistered_EDR_486()
		{
			AssertNativePlayable(
				"EDR_486",
				115041,
				"Scorching Observer",
				"<b>Rush</b>\n<b>Lifesteal</b>",
				(CardSet)2002,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				CardType.MINION,
				9,
				7,
				9,
				Race.DEMON,
				new GameTag[] { GameTag.LIFESTEAL, GameTag.RUSH }
			);
		}

		[Fact]
		public void Unregistered_GDB_452()
		{
			AssertNativePlayable(
				"GDB_452",
				110973,
				"Shield of Askara",
				"<b>Taunt</b>\n<b>Divine Shield</b>\n<b>Lifesteal</b>",
				(CardSet)2003,
				CardClass.PRIEST,
				Rarity.COMMON,
				CardType.MINION,
				6,
				4,
				8,
				Race.DRAENEI,
				new GameTag[] { GameTag.DIVINE_SHIELD, GameTag.LIFESTEAL, GameTag.TAUNT }
			);
		}

		[Fact]
		public void Unregistered_SCH_137()
		{
			AssertNativePlayable(
				"SCH_137",
				59579,
				"Frazzled Freshman",
				null,
				CardSet.SCHOLOMANCE,
				CardClass.PRIEST,
				Rarity.COMMON,
				CardType.MINION,
				1,
				1,
				4,
				Race.INVALID,
				new GameTag[] {  }
			);
		}

		[Fact]
		public void Unregistered_SCH_143()
		{
			AssertNativePlayable(
				"SCH_143",
				59595,
				"Divine Rager",
				"<b>Divine Shield</b>",
				CardSet.SCHOLOMANCE,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				CardType.MINION,
				4,
				5,
				1,
				Race.ELEMENTAL,
				new GameTag[] { GameTag.DIVINE_SHIELD }
			);
		}

		[Fact]
		public void Unregistered_SCH_145()
		{
			AssertNativePlayable(
				"SCH_145",
				59599,
				"Desk Imp",
				null,
				CardSet.SCHOLOMANCE,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				CardType.MINION,
				0,
				1,
				1,
				Race.DEMON,
				new GameTag[] {  }
			);
		}

		[Fact]
		public void Unregistered_SCH_310()
		{
			AssertNativePlayable(
				"SCH_310",
				59013,
				"Lab Partner",
				"<b>Spell Damage +1</b>",
				CardSet.SCHOLOMANCE,
				CardClass.MAGE,
				Rarity.COMMON,
				CardType.MINION,
				1,
				1,
				3,
				Race.INVALID,
				new GameTag[] { GameTag.SPELLPOWER }
			);
		}

		[Fact]
		public void Unregistered_SCH_712()
		{
			AssertNativePlayable(
				"SCH_712",
				59963,
				"Judicious Junior",
				"<b>Lifesteal</b>",
				CardSet.SCHOLOMANCE,
				CardClass.PALADIN,
				Rarity.COMMON,
				CardType.MINION,
				6,
				4,
				9,
				Race.INVALID,
				new GameTag[] { GameTag.LIFESTEAL }
			);
		}

		[Fact]
		public void Unregistered_TIME_045()
		{
			AssertNativePlayable(
				"TIME_045",
				120856,
				"Whelp of the Infinite",
				"<b>Poisonous</b>\n<b>Reborn</b>",
				(CardSet)2004,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				CardType.MINION,
				3,
				1,
				4,
				Race.DRAGON,
				new GameTag[] { GameTag.POISONOUS, GameTag.REBORN }
			);
		}

		[Fact]
		public void Unregistered_TIME_056()
		{
			AssertNativePlayable(
				"TIME_056",
				120961,
				"Whelp of the Bronze",
				"<b>Lifesteal</b>\n<b>Divine Shield</b>",
				(CardSet)2004,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				CardType.MINION,
				3,
				4,
				1,
				Race.DRAGON,
				new GameTag[] { GameTag.DIVINE_SHIELD, GameTag.LIFESTEAL }
			);
		}

		[Fact]
		public void Unregistered_TIME_856()
		{
			AssertNativePlayable(
				"TIME_856",
				119632,
				"Algeth'ar Instructor",
				"<b>Spell Damage +2</b>",
				(CardSet)2004,
				CardClass.MAGE,
				Rarity.COMMON,
				CardType.MINION,
				5,
				4,
				7,
				Race.DRAGON,
				new GameTag[] { GameTag.SPELLPOWER }
			);
		}

		[Fact]
		public void Unregistered_TLC_248()
		{
			AssertNativePlayable(
				"TLC_248",
				118238,
				"Ultragigasaur",
				null,
				(CardSet)2005,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				CardType.MINION,
				11,
				14,
				28,
				Race.BEAST,
				new GameTag[] {  }
			);
		}

		[Fact]
		public void Unregistered_TSC_053()
		{
			AssertNativePlayable(
				"TSC_053",
				72648,
				"Rainbow Glowscale",
				"<b>Spell Damage +1</b>",
				(CardSet)2006,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				CardType.MINION,
				2,
				2,
				3,
				(Race)39,
				new GameTag[] { GameTag.SPELLPOWER }
			);
		}

		[Fact]
		public void Unregistered_TTN_710()
		{
			AssertNativePlayable(
				"TTN_710",
				97570,
				"Ancient Totem",
				null,
				(CardSet)2007,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				CardType.MINION,
				0,
				0,
				3,
				Race.TOTEM,
				new GameTag[] {  }
			);
		}

		[Fact]
		public void Unregistered_VAN_CS2_080()
		{
			AssertNativePlayable(
				"VAN_CS2_080",
				68354,
				"Assassin's Blade",
				null,
				CardSet.EXPERT1,
				CardClass.ROGUE,
				Rarity.FREE,
				CardType.WEAPON,
				5,
				3,
				4,
				Race.INVALID,
				new GameTag[] {  }
			);
		}

		[Fact]
		public void Unregistered_VAN_CS2_091()
		{
			AssertNativePlayable(
				"VAN_CS2_091",
				68363,
				"Light's Justice",
				null,
				CardSet.EXPERT1,
				CardClass.PALADIN,
				Rarity.FREE,
				CardType.WEAPON,
				1,
				1,
				4,
				Race.INVALID,
				new GameTag[] {  }
			);
		}

		[Fact]
		public void Unregistered_VAN_CS2_106()
		{
			AssertNativePlayable(
				"VAN_CS2_106",
				68375,
				"Fiery War Axe",
				null,
				CardSet.EXPERT1,
				CardClass.WARRIOR,
				Rarity.FREE,
				CardType.WEAPON,
				2,
				3,
				2,
				Race.INVALID,
				new GameTag[] {  }
			);
		}

		[Fact]
		public void Unregistered_VAN_CS2_112()
		{
			AssertNativePlayable(
				"VAN_CS2_112",
				68377,
				"Arcanite Reaper",
				null,
				CardSet.EXPERT1,
				CardClass.WARRIOR,
				Rarity.FREE,
				CardType.WEAPON,
				5,
				5,
				2,
				Race.INVALID,
				new GameTag[] {  }
			);
		}

		[Fact]
		public void Unregistered_VAN_CS2_142()
		{
			AssertNativePlayable(
				"VAN_CS2_142",
				68390,
				"Kobold Geomancer",
				"<b>Spell Damage +1</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				CardType.MINION,
				2,
				2,
				2,
				Race.INVALID,
				new GameTag[] { GameTag.SPELLPOWER }
			);
		}

		[Fact]
		public void Unregistered_VAN_CS2_155()
		{
			AssertNativePlayable(
				"VAN_CS2_155",
				68393,
				"Archmage",
				"<b>Spell Damage +1</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				CardType.MINION,
				6,
				4,
				7,
				Race.INVALID,
				new GameTag[] { GameTag.SPELLPOWER }
			);
		}

		[Fact]
		public void Unregistered_VAN_CS2_197()
		{
			AssertNativePlayable(
				"VAN_CS2_197",
				68405,
				"Ogre Magi",
				"<b>Spell Damage +1</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				CardType.MINION,
				4,
				4,
				4,
				Race.INVALID,
				new GameTag[] { GameTag.SPELLPOWER }
			);
		}

		[Fact]
		public void Unregistered_VAN_EX1_032()
		{
			AssertNativePlayable(
				"VAN_EX1_032",
				69822,
				"Sunwalker",
				"<b>Taunt</b>\n<b>Divine Shield</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.RARE,
				CardType.MINION,
				6,
				4,
				5,
				Race.INVALID,
				new GameTag[] { GameTag.DIVINE_SHIELD, GameTag.TAUNT }
			);
		}

		[Fact]
		public void Unregistered_VAN_EX1_067()
		{
			AssertNativePlayable(
				"VAN_EX1_067",
				69835,
				"Argent Commander",
				"<b>Charge</b>\n<b>Divine Shield</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.RARE,
				CardType.MINION,
				6,
				4,
				2,
				Race.INVALID,
				new GameTag[] { GameTag.CHARGE, GameTag.DIVINE_SHIELD }
			);
		}

		[Fact]
		public void Unregistered_VAN_EX1_563()
		{
			AssertNativePlayable(
				"VAN_EX1_563",
				69979,
				"Malygos",
				"<b>Spell Damage +5</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.LEGENDARY,
				CardType.MINION,
				9,
				4,
				12,
				Race.DRAGON,
				new GameTag[] { GameTag.SPELLPOWER }
			);
		}

		[Fact]
		public void Unregistered_VAN_EX1_582()
		{
			AssertNativePlayable(
				"VAN_EX1_582",
				68476,
				"Dalaran Mage",
				"<b>Spell Damage +1</b>",
				CardSet.EXPERT1,
				CardClass.NEUTRAL,
				Rarity.FREE,
				CardType.MINION,
				3,
				1,
				4,
				Race.INVALID,
				new GameTag[] { GameTag.SPELLPOWER }
			);
		}

		[Fact]
		public void Unregistered_WC_037()
		{
			AssertNativePlayable(
				"WC_037",
				63632,
				"Venomstrike Bow",
				"<b>Poisonous</b>",
				(CardSet)2008,
				CardClass.HUNTER,
				Rarity.RARE,
				CardType.WEAPON,
				4,
				1,
				2,
				Race.INVALID,
				new GameTag[] { GameTag.POISONOUS }
			);
		}

		[Fact]
		public void Unregistered_WON_312()
		{
			AssertNativePlayable(
				"WON_312",
				103215,
				"Wickerflame Burnbristle",
				"<b>Taunt</b>\n<b>Divine Shield</b>\n<b>Lifesteal</b>",
				(CardSet)2009,
				CardClass.PALADIN,
				Rarity.LEGENDARY,
				CardType.MINION,
				3,
				3,
				3,
				Race.INVALID,
				new GameTag[] { GameTag.DIVINE_SHIELD, GameTag.LIFESTEAL, GameTag.TAUNT }
			);
		}

		[Fact]
		public void Unregistered_WON_365()
		{
			AssertNativePlayable(
				"WON_365",
				106568,
				"Street Trickster",
				"<b>Spell Damage +2</b>",
				(CardSet)2009,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				CardType.MINION,
				3,
				0,
				7,
				Race.DEMON,
				new GameTag[] { GameTag.SPELLPOWER }
			);
		}

		[Fact]
		public void Unregistered_WON_366()
		{
			AssertNativePlayable(
				"WON_366",
				106578,
				"Worgen Greaser",
				null,
				(CardSet)2009,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				CardType.MINION,
				4,
				6,
				5,
				Race.INVALID,
				new GameTag[] {  }
			);
		}

		[Fact]
		public void Unregistered_WW_376()
		{
			AssertNativePlayable(
				"WW_376",
				101461,
				"Cactus Rager",
				"<b>Poisonous</b>",
				(CardSet)2010,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				CardType.MINION,
				2,
				5,
				1,
				Race.INVALID,
				new GameTag[] { GameTag.POISONOUS }
			);
		}

		[Fact]
		public void Unregistered_YOD_010()
		{
			AssertNativePlayable(
				"YOD_010",
				56077,
				"Shotbot",
				"<b>Reborn</b>",
				CardSet.DRAGONS,
				CardClass.PALADIN,
				Rarity.COMMON,
				CardType.MINION,
				2,
				2,
				2,
				Race.MECHANICAL,
				new GameTag[] { GameTag.REBORN }
			);
		}

		[Fact]
		public void Unregistered_YOP_031()
		{
			AssertNativePlayable(
				"YOP_031",
				61969,
				"Crabrider",
				"<b><b>Rush</b>\nWindfury</b>",
				(CardSet)2001,
				CardClass.NEUTRAL,
				Rarity.COMMON,
				CardType.MINION,
				2,
				1,
				4,
				Race.MURLOC,
				new GameTag[] { GameTag.RUSH, GameTag.WINDFURY }
			);
		}

		private static void AssertAliasPlayable(string cardId, string sourceId)
		{
			Card card = Cards.FromId(cardId);
			Card source = Cards.FromId(sourceId);
			Assert.NotNull(card);
			Assert.NotNull(source);
			Assert.True(card.Collectible);
			Assert.True(card.Implemented);
			Assert.True(source.Implemented);
			Assert.NotNull(card.Power);
			Assert.Same(source.Power, card.Power);
			PlayThroughLegalOptions(card);
		}

		private static void AssertNativePlayable(string cardId, int dbfId, string name, string text, CardSet set, CardClass cardClass, Rarity rarity, CardType type, int cost, int attack, int health, Race race, GameTag[] mechanics)
		{
			Card card = Cards.FromId(cardId);
			Assert.NotNull(card);
			Assert.Equal(cardId, card.Id);
			Assert.Equal(dbfId, card.AssetId);
			Assert.Equal(name, card.Name);
			Assert.Equal(text, card.Text);
			Assert.Equal(set, card.Set);
			Assert.Equal(cardClass, card.Class);
			Assert.Equal(rarity, card.Rarity);
			Assert.Equal(type, card.Type);
			Assert.Equal(cost, card.Cost);
			Assert.Equal(attack, card.ATK);
			Assert.Equal(race, card.GetRawRace());
			Assert.True(card.Collectible);
			Assert.True(card.Implemented);
			foreach (GameTag tag in new[] { GameTag.TAUNT, GameTag.CHARGE, GameTag.STEALTH, GameTag.POISONOUS, GameTag.DIVINE_SHIELD, GameTag.WINDFURY, GameTag.LIFESTEAL, GameTag.RUSH, GameTag.REBORN, GameTag.SPELLPOWER })
				Assert.Equal(mechanics.Contains(tag), card[tag] > 0);
			PlayThroughLegalOptions(card);
		}

		private static Minion AddFixture(Game game, Controller controller, Card card)
		{
			IPlayable entity = Generic.DrawCard(controller, card);
			Minion minion = Assert.IsType<Minion>(entity);
			controller.HandZone.Remove(entity);
			Generic.SummonBlock.Invoke(game, minion, -1, null);
			return minion;
		}

		private static Card FindFixtureCard(Card testedCard, Func<Card, bool> predicate)
		{
			return Cards.All.First(card => card.Id != testedCard.Id && card.Collectible && card.Implemented && card.Type == CardType.MINION && predicate(card));
		}

		private static void PrepareLegalState(Game game, Card card)
		{
			Minion ownFixture = AddFixture(game, game.CurrentPlayer, Cards.FromId("CS2_172"));
			Minion enemyFixture = AddFixture(game, game.CurrentOpponent, Cards.FromId("CS2_172"));
			AddFixture(game, game.CurrentPlayer, Cards.FromId("CS2_172"));
			ownFixture.Damage = 1;
			enemyFixture.Damage = 1;
			foreach (var requirement in card.PlayRequirements)
			{
				switch (requirement.Key)
				{
					case PlayReq.REQ_TARGET_WITH_RACE:
						Card raceCard = FindFixtureCard(card, candidate => candidate.GetRawRace() == (Race)requirement.Value);
						AddFixture(game, game.CurrentPlayer, raceCard);
						AddFixture(game, game.CurrentOpponent, raceCard);
						break;
					case PlayReq.REQ_TARGET_MAX_ATTACK:
						Card lowAttackCard = FindFixtureCard(card, candidate => candidate.ATK <= requirement.Value);
						AddFixture(game, game.CurrentPlayer, lowAttackCard);
						AddFixture(game, game.CurrentOpponent, lowAttackCard);
						break;
					case PlayReq.REQ_TARGET_MIN_ATTACK:
						Card highAttackCard = FindFixtureCard(card, candidate => candidate.ATK >= requirement.Value);
						AddFixture(game, game.CurrentPlayer, highAttackCard);
						AddFixture(game, game.CurrentOpponent, highAttackCard);
						break;
					case PlayReq.REQ_TARGET_IF_AVAILABLE_AND_DRAGON_IN_HAND:
						Card dragonCard = FindFixtureCard(card, candidate => candidate.GetRawRace() == Race.DRAGON);
						Generic.DrawCard(game.CurrentPlayer, dragonCard);
						break;
					case PlayReq.REQ_WEAPON_EQUIPPED:
					case PlayReq.REQ_TARGET_IF_AVAILABLE_AND_HERO_HAS_ATTACK:
						IPlayable weapon = Generic.DrawCard(game.CurrentPlayer, Cards.FromId("CS2_106"));
						weapon.Cost = 0;
						Assert.True(game.Process(PlayCardTask.Any(game.CurrentPlayer, weapon)));
						break;
					case PlayReq.REQ_TARGET_FOR_COMBO:
						IPlayable coin = Generic.DrawCard(game.CurrentPlayer, Cards.FromId("GAME_005"));
						coin.Cost = 0;
						Assert.True(game.Process(PlayCardTask.Any(game.CurrentPlayer, coin)));
						break;
				}
			}
			game.DeathProcessingAndAuraUpdate();
		}

		private static void PlayThroughLegalOptions(Card card)
		{
			CardClass heroClass = card.Class == CardClass.NEUTRAL ? CardClass.MAGE : card.Class;
			Game game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				Player1HeroClass = heroClass,
				Player2HeroClass = heroClass,
				FillDecks = true,
				FillDecksPredictably = true,
				Shuffle = false
			});
			game.StartGame();
			game.CurrentPlayer.BaseMana = 10;
			PrepareLegalState(game, card);
			IPlayable entity = Generic.DrawCard(game.CurrentPlayer, card);
			entity.Cost = 0;
			PlayerTask option = game.CurrentPlayer.Options().FirstOrDefault(task => task.PlayerTaskType == PlayerTaskType.PLAY_CARD && task.Source != null && task.Source.Id == entity.Id);
			Assert.NotNull(option);
			Assert.True(game.Process(option));
			Assert.DoesNotContain(entity, game.CurrentPlayer.HandZone);
			if (card.Type == CardType.MINION)
			{
				Assert.NotNull(entity.Zone);
				Assert.Contains(entity.Zone.Type, new[] { Zone.PLAY, Zone.GRAVEYARD, Zone.SETASIDE });
				if (entity.Zone.Type == Zone.PLAY)
					Assert.Contains(game.CurrentPlayer.BoardZone, minion => minion.Id == entity.Id);
			}
			if (card.Type == CardType.WEAPON)
				Assert.Equal(entity.Id, game.CurrentPlayer.Hero.Weapon.Id);
		}
	}
}
