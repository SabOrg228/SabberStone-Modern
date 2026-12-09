// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
	public class HeroReplacementTest
	{
		// The engine preserves health, damage, armor and the equipped weapon when a hero
		// card is played, and moves the old hero and hero power to the setaside zone.
		[Fact]
		public void PlayingHeroCardKeepsHealthDamageArmorAndWeaponAndMovesOldHeroToSetaside()
		{
			var game = new Game(new GameConfig
			{
				StartPlayer = 1,
				Player1HeroClass = CardClass.ROGUE,
				Player1HeroCard = Cards.FromId("HERO_01"),
				Player2HeroClass = CardClass.MAGE,
				FillDecks = true,
				FillDecksPredictably = true
			});
			game.StartGame();
			game.Player1.BaseMana = 10;

			Hero oldHero = game.Player1.Hero;
			HeroPower oldPower = oldHero.HeroPower;
			Assert.Equal("HERO_01", oldHero.Card.Id);
			Assert.Equal("CS2_102", oldPower.Card.Id);

			oldHero.Damage = 7;
			oldHero.GainArmor(oldHero, 3);
			var weapon = (Weapon)Entity.FromCard(game.Player1, Cards.FromId("CS2_106"));
			oldHero.AddWeapon(weapon);

			IPlayable heroCard = Generic.DrawCard(game.Player1, Cards.FromName("Valeera the Hollow"));
			PlayerTask play = game.Player1.Options().Single(option =>
				option.PlayerTaskType == PlayerTaskType.PLAY_CARD && option.Source.Id == heroCard.Id);
			Assert.True(game.Process(play));

			Hero newHero = game.Player1.Hero;
			Assert.Equal("ICC_827", newHero.Card.Id);
			Assert.Equal("ICC_827p", newHero.HeroPower.Card.Id);
			Assert.Equal(oldHero.BaseHealth, newHero.BaseHealth);
			Assert.Equal(7, newHero.Damage);
			Assert.Equal(23, newHero.Health);
			Assert.Equal(3 + 5, newHero.Armor);
			Assert.Same(weapon, newHero.Weapon);
			Assert.Equal(weapon.Id, newHero.EquippedWeapon);

			Assert.Contains(oldHero, game.Player1.SetasideZone);
			Assert.Contains(oldPower, game.Player1.SetasideZone);
			Assert.Null(oldHero.Weapon);
		}
	}
}
