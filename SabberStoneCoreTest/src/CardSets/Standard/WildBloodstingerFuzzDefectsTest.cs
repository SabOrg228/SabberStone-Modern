// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using Generic = SabberStoneCore.Actions.Generic;
using static SabberStoneCoreTest.CardSets.Standard.OngoingSlotTest;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class WildBloodstingerFuzzDefectsTest
	{
		private static void EndTurn(Game game) => game.Process(EndTurnTask.Any(game.CurrentPlayer));

		private static void HeroAttacksHero(Game game)
		{
			PlayerTask attack = game.CurrentPlayer.Options().FirstOrDefault(o =>
				o.PlayerTaskType == PlayerTaskType.HERO_ATTACK && ReferenceEquals(o.Target, game.CurrentOpponent.Hero));
			Assert.NotNull(attack);
			game.Process(attack);
		}

		// s751 (NullReferenceException@Character.TakeDamage), s141 (NullReferenceException@Trigger.Validate):
		// on a full enemy board the minion left the hand, was never summoned, and was still attacked.
		[Fact]
		public void WildBloodstinger_FullEnemyBoard_DoesNothing()
		{
			Game game = NewGame();
			for (int i = 0; i < 7; i++)
				Play(game, "CS2_231"); // Wisp
			IPlayable golem = Generic.DrawCard(game.Player1, Cards.FromId("CS2_186")); // War Golem
			EndTurn(game);

			var blood = (Minion)Play(game, "ULD_212");

			Assert.Equal(Zone.HAND, golem.Zone.Type);
			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(0, blood.Damage);
			Assert.Equal(game.Hash(), game.Clone(resetRandomSeed: false).Hash());
		}

		// Same card, own board full: SummonTask checked the caller's board, so the opponent's minion went to the
		// graveyard instead of entering the opponent's board.
		[Fact]
		public void WildBloodstinger_FullOwnBoard_SummonsOnTheEnemyBoard()
		{
			Game game = NewGame();
			EndTurn(game);
			for (int i = 0; i < 6; i++)
				Play(game, "CS2_231");
			CardPlayTestHelper.Clear(game.Player1.HandZone); // the only minion in the enemy hand is the golem
			IPlayable golem = Generic.DrawCard(game.Player1, Cards.FromId("CS2_186"));

			var blood = (Minion)Play(game, "ULD_212");

			Assert.Equal(7, game.Player2.BoardZone.Count);
			Assert.Contains(golem, game.Player1.BoardZone);
			Assert.Equal(blood.AttackDamage, ((Minion)golem).Damage);
			Assert.Equal(((Minion)golem).AttackDamage, blood.Damage);
		}

		// s141 root (Generic.SummonBlock): on a full board the summon does not happen, but after-summon triggers
		// still ran. DEEP_019 copies a minion through Generic.Copy -> SummonBlock; Knife Juggler must not throw.
		[Fact]
		public void SummonOnFullBoard_DoesNotRunAfterSummonTriggers()
		{
			Game game = NewGame();
			var juggler = (Minion)Play(game, "NEW1_019");
			Play(game, "CS2_189", juggler); // Elven Archer: 1 damage, DEEP_019 needs a damaged minion
			for (int i = 0; i < 4; i++)
				Play(game, "CS2_231");
			EndTurns(game);
			IPlayable location = Play(game, "DEEP_019");
			Assert.True(game.Player1.BoardZone.IsFull);
			int enemyHealth = game.Player2.Hero.Health;

			game.Process(game.Player1.Options().First(o => o.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
				ReferenceEquals(o.Source, location) && ReferenceEquals(o.Target, juggler)));

			Assert.Equal(7, game.Player1.BoardZone.Count);
			Assert.Equal(enemyHealth, game.Player2.Hero.Health);
			Assert.Equal(game.Hash(), game.Clone(resetRandomSeed: false).Hash());
		}

		// w130 (ArgumentOutOfRangeException@AuraEffects..ctor): Dire Wolf Alpha's AdjacentAura buffed a location.
		[Fact]
		public void DireWolfAlpha_NextToLocation_DoesNotBuffIt()
		{
			Game game = NewGame();
			IPlayable location = Play(game, "DEEP_019");
			var wolf = (Minion)Play(game, "EX1_162");
			var wisp = (Minion)Play(game, "CS2_231");

			Assert.Equal(Zone.PLAY, location.Zone.Type);
			Assert.Equal(wolf.ZonePosition - 1, ((Minion)location).ZonePosition);
			Assert.Null(location.AuraEffects);
			Assert.Equal(wisp.Card.ATK + 1, wisp.AttackDamage);
			Assert.Equal(game.Hash(), game.Clone(resetRandomSeed: false).Hash());
		}

		// w2047 (ArgumentOutOfRangeException@DiscoverTask.GetAnotherClassWeapons): no branch for Demon Hunter
		// and Death Knight.
		[Theory]
		[InlineData(CardClass.DEMONHUNTER)]
		[InlineData(CardClass.DEATHKNIGHT)]
		[InlineData(CardClass.ROGUE)]
		public void StolenSteel_DiscoversAnotherClassWeapon(CardClass cls)
		{
			var game = new Game(new GameConfig
			{
				RandomSeed = 251952,
				StartPlayer = 1,
				FormatType = FormatType.FT_WILD,
				Player1HeroClass = cls,
				Player2HeroClass = CardClass.PRIEST,
				Player1Deck = TestUtils.VanillaDeck(),
				Player2Deck = TestUtils.VanillaDeck(),
				FillDecks = false,
				Shuffle = false,
				Logging = false
			});
			game.StartGame();
			game.Player1.BaseMana = 10;

			Play(game, "TRL_156");

			Assert.NotNull(game.Player1.Choice);
			Card[] offered = game.Player1.Choice.Choices.Select(id => game.IdEntityDic[id].Card).ToArray();
			Assert.Equal(3, offered.Length);
			Assert.All(offered, c => Assert.Equal(CardType.WEAPON, c.Type));
			Assert.All(offered, c => Assert.NotEqual(cls, c.Class));
		}

		// w3936 (Exception@IncludeAdjacentTask) and w4948 (InvalidCastException@SummonCopyTask): secrets that
		// react to "a minion attacks your hero" fired on a hero attack. ULD_239 has the same trigger without a crash.
		[Theory]
		[InlineData("LOOT_210")] // Sudden Betrayal
		[InlineData("DMF_513")]  // Shadow Clone
		[InlineData("ULD_239")]  // Flame Ward
		public void MinionAttackSecret_IgnoresHeroAttack(string secretId)
		{
			Game game = NewGame();
			Play(game, secretId);
			Assert.Equal(1, game.Player1.SecretZone.Count);
			EndTurn(game);
			var enemy = (Minion)Play(game, "CS2_186");
			var wisp = (Minion)Play(game, "CS2_231"); // two minions: LOOT_210 skips a board of one
			Play(game, "CS2_106"); // Fiery War Axe
			int health = game.Player1.Hero.Health;

			HeroAttacksHero(game);

			Assert.Equal(1, game.Player1.SecretZone.Count);
			Assert.Equal(health - game.Player2.Hero.AttackDamage, game.Player1.Hero.Health);
			Assert.Equal(2, game.Player2.BoardZone.Count);
			Assert.Equal(0, enemy.Damage);
			Assert.Equal(0, wisp.Damage);
		}

		// Positive control for the same secrets: a minion's attack still triggers them.
		[Fact]
		public void FlameWard_MinionAttack_StillTriggers()
		{
			Game game = NewGame();
			Play(game, "ULD_239");
			EndTurn(game);
			var raider = (Minion)Play(game, "CS2_124"); // Wolfrider, Charge
			var golem = (Minion)Play(game, "CS2_186");

			game.Process(game.Player2.Options().First(o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
				ReferenceEquals(o.Source, raider) && ReferenceEquals(o.Target, game.Player1.Hero)));

			Assert.Equal(0, game.Player1.SecretZone.Count);
			Assert.Equal(3, golem.Damage);
		}
	}
}
