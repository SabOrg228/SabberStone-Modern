// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	public class HeroesTest
	{
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void RenoUsesTheOriginalDeckToDecideWhetherToRemoveEnemyMinions(bool duplicate)
		{
			var deck = new[] { "CS2_182", duplicate ? "CS2_182" : "EX1_011", "EX1_016", "CS2_024", "CS2_029" }
				.Select(Cards.FromId).ToList();
			var game = new Game(new GameConfig
			{
				StartPlayer = 1, Player1Deck = deck, Player2Deck = deck, FillDecks = false, Shuffle = false,
				Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.PRIEST
			});
			game.StartGame();
			game.Player1.BaseMana = 10;
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_029");
			var enemy = CardPlayTestHelper.Board(game.Player2, "EX1_029");
			var friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "WW_0700");
			if (duplicate)
				Assert.Same(enemy, Assert.Single(game.Player2.BoardZone));
			else
				Assert.Empty(game.Player2.BoardZone);
			Assert.DoesNotContain(enemy, game.Player2.GraveyardZone);
			Assert.Same(friendly, Assert.Single(game.Player1.BoardZone));
			Assert.Equal(5, game.Player1.Hero.Armor);
			var first = game.Player1.Hero.HeroPower.Card.Id;
			Assert.StartsWith("WW_0700p", first);
			Assert.NotEqual("WW_0700p", first);
			CardPlayTestHelper.PassRound(game);
			Assert.NotEqual(first, game.Player1.Hero.HeroPower.Card.Id);
		}

		[Fact]
		public void GuffRaisesTheCapAndGainsAnEmptyCrystal()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			var draw = Assert.Single(CardPlayTestHelper.Deck(game.Player1, "CS2_182"));
			CardPlayTestHelper.PlayFromHand(game, "AV_205");
			Assert.Equal(20, game.Player1[GameTag.MAXRESOURCES]);
			Assert.Equal(11, game.Player1.BaseMana);
			Assert.Equal(5, game.Player1.RemainingMana);
			Assert.Same(draw, Assert.Single(game.Player1.HandZone));
			var option = CardPlayTestHelper.HeroPowerOptions(game).Single(o => o.ChooseOne == 2);
			Assert.True(game.Process(option));
			Assert.Equal(12, game.Player1.BaseMana);
			Assert.Equal(3, game.Player1.RemainingMana);
			CardPlayTestHelper.PassRound(game);
			var next = Assert.Single(CardPlayTestHelper.Deck(game.Player1, "CS2_029"));
			Assert.True(game.Process(CardPlayTestHelper.HeroPowerOptions(game).Single(o => o.ChooseOne == 1)));
			Assert.Contains(next, game.Player1.HandZone);
			Assert.Equal(13, game.Player1.BaseMana);
		}

		[Fact]
		public void KerriganSummonsBothQueensAndDamagesAllEnemies()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.PlayFromHand(game, "SC_004");
			Assert.Equal(new[] { "SC_003", "SC_003" }, game.Player1.BoardZone.Select(m => m.Card.Id));
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(3, game.Player2.Hero.Damage);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(11, enemy.Damage + game.Player2.Hero.Damage);
		}

		[Fact]
		public void CarielEquipsWeaponAndRoundsIncomingDamageUp()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.PALADIN, CardClass.MAGE);
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.PlayFromHand(game, "AV_206");
			Assert.Equal(2, enemy.Damage);
			Assert.Equal(2, game.Player2.Hero.Damage);
			Assert.Equal("AV_146", game.Player1.Hero.Weapon.Card.Id);
			var handMinion = Assert.IsType<Minion>(CardPlayTestHelper.Hand(game, "CS2_182"));
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(8, handMinion.AttackDamage);
			Assert.Equal(9, handMinion.BaseHealth);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			Assert.Equal(5, game.Player1.Hero.Weapon.Durability);
			CardPlayTestHelper.EndTurn(game);
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player1.Hero);
			Assert.Equal(3, game.Player1.Hero.Armor);
		}

		[Fact]
		public void DawngraspRecastsARecordedSpellAndUpgradesOnExactLethal()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player2.Hero);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "AV_200");
			Assert.Equal(12, game.Player2.Hero.Damage + game.Player1.Hero.Damage + 5 - game.Player1.Hero.Armor);
			int enemyDamage = game.Player2.Hero.Damage;
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_172");
			CardPlayTestHelper.UseHeroPower(game, enemy);
			Assert.Contains(enemy, game.Player2.GraveyardZone);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			Assert.Equal(enemyDamage + 4, game.Player2.Hero.Damage);
		}

		[Fact]
		public void TavishDiscoversAndCastsTwoDifferentImprovedSecrets()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.HUNTER);
			CardPlayTestHelper.PlayFromHand(game, "AV_113");
			var first = Pick(game, 0).Card.Id;
			Assert.Equal(first, Assert.Single(game.Player1.SecretZone).Card.Id);
			Assert.DoesNotContain(CardPlayTestHelper.ChoiceCards(game), card => card.Id == first);
			var second = Pick(game, 0).Card.Id;
			Assert.Equal(new[] { first, second }, game.Player1.SecretZone.Select(s => s.Card.Id));
			Assert.Empty(game.Player1.HandZone);
		}

		[Fact]
		public void ImprovedIceTrapReturnsTheSameSpellAndIncreasesItsCost()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.HUNTER, CardClass.MAGE);
			CardPlayTestHelper.PlayFromHand(game, "AV_113t9");
			CardPlayTestHelper.EndTurn(game);
			var spell = CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player1.Hero);
			Assert.Same(spell, Assert.Single(game.Player2.HandZone, card => card.Card.Id == "CS2_024"));
			Assert.Equal(4, spell.Cost);
			Assert.Equal(0, game.Player1.Hero.Damage);
			Assert.Empty(game.Player1.SecretZone);
			CardPlayTestHelper.Play(game, spell, game.Player1.Hero);
			Assert.Equal(3, game.Player1.Hero.Damage);
		}

		[Fact]
		public void KurtrusCountsHeroAttacksAndRefreshesAfterFriendlyMinionAttacks()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.DEMONHUNTER);
			CardPlayTestHelper.UseHeroPower(game);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, game.Player2.Hero);
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.PlayFromHand(game, "AV_204");
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.All(game.Player1.BoardZone, minion => Assert.Equal(2, minion.AttackDamage));
			CardPlayTestHelper.UseHeroPower(game);
			CardPlayTestHelper.Attack(game, game.Player1.BoardZone[0], enemy);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(4, game.Player1.Hero.AttackDamage);
		}

		[Fact]
		public void ScabbsBouncesBothSidesAndDiscountsOnlyTheNextCard()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.ROGUE);
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			var friendly = CardPlayTestHelper.Board(game.Player1, "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, "AV_203");
			Assert.Same(enemy, Assert.Single(game.Player2.HandZone));
			Assert.Same(friendly, Assert.Single(game.Player1.HandZone));
			Assert.Equal(new[] { "AV_203t", "AV_203t" }, game.Player1.BoardZone.Select(m => m.Card.Id));
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(2, friendly.Cost);
			CardPlayTestHelper.Play(game, friendly);
			Assert.Equal(4, CardPlayTestHelper.Hand(game, "CS2_182").Cost);
		}

		[Fact]
		public void XyrellaRepeatsFriendlyDeathrattlesAndFlipsHerPower()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.PRIEST);
			CardPlayTestHelper.Board(game.Player1, "EX1_556");
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", game.Player1.BoardZone[0]);
			Assert.Equal(1, game.Player1.BoardZone.Count);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "AV_207");
			Assert.Equal(2, game.Player1.BoardZone.Count);
			Assert.Equal("AV_207p", game.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal("AV_207p2", game.Player1.Hero.HeroPower.Card.Id);
		}

		[Fact]
		public void HorsemanDestroysHighestAttackAndDrawingHisHeadChangesPower()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT);
			CardPlayTestHelper.ClearDeck(game.Player1);
			var highest = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			var other = CardPlayTestHelper.Board(game.Player2, "CS2_168");
			CardPlayTestHelper.PlayFromHand(game, "TOY_829");
			Assert.Same(other, Assert.Single(game.Player2.BoardZone));
			Assert.Contains(highest, game.Player2.GraveyardZone);
			Assert.Equal("TOY_829t", Assert.Single(game.Player1.DeckZone).Card.Id);
			Assert.Equal("TOY_829hp3", game.Player1.Hero.HeroPower.Card.Id);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal("TOY_829hp", game.Player1.Hero.HeroPower.Card.Id);
			Assert.Equal("TOY_829t2", game.Player1.Hero.Card.Id);
			Assert.Equal(4, game.Player1.Hero.Armor);
			CardPlayTestHelper.UseHeroPower(game, game.Player2.Hero);
			Assert.Equal(3, game.Player2.Hero.Damage);
			Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.True(card.IsRace(Race.UNDEAD)));
		}

		[Fact]
		public void ArtanisSummonsTwoZealotsAndPermanentlyDiscountsProtossMinions()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.DRUID);
			CardPlayTestHelper.PlayFromHand(game, "SC_754");
			Assert.Equal(new[] { "SC_751t", "SC_751t" }, game.Player1.BoardZone.Select(m => m.Card.Id));
			Assert.Equal(1, CardPlayTestHelper.Hand(game, "SC_751t").Cost);
			Assert.Equal(4, CardPlayTestHelper.Hand(game, "CS2_182").Cost);
			CardPlayTestHelper.PassRound(game);
			Assert.Equal(1, CardPlayTestHelper.Hand(game, "SC_751t").Cost);
		}

		[Fact]
		public void BrukanOffersDistinctInvocationsThenUsesAConcreteHeroPower()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			int spellsResolved = 0;
			game.TriggerManager.SpellCastResolvedTrigger += _ => spellsResolved++;
			CardPlayTestHelper.PlayFromHand(game, "AV_258");
			Assert.Equal("AV_258pt7", game.Player1.Hero.HeroPower.Card.Id);
			var ids = CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).ToArray();
			Assert.Equal(4, ids.Length);
			var first = Pick(game, System.Array.IndexOf(ids, "AV_258t3")).Card.Id;
			Assert.Equal(6, game.Player2.Hero.Damage);
			Assert.DoesNotContain(CardPlayTestHelper.ChoiceCards(game), card => card.Id == first);
			var options = CardPlayTestHelper.ChoiceCards(game).Select(c => c.Id).ToArray();
			Pick(game, System.Array.IndexOf(options, "AV_258t"));
			Assert.Equal(new[] { "AV_258t6", "AV_258t6" }, game.Player1.BoardZone.Select(m => m.Card.Id));
			Assert.Equal(0, spellsResolved);
			Assert.Contains(game.Player1.Hero.HeroPower.Card.Id, new[] { "AV_258pt", "AV_258p2", "AV_258pt3", "AV_258pt4" });
		}

		[Fact]
		public void TamsinDamagesBothBoardsAndAddsThreeRifts()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.WARLOCK);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182", "CS2_182");
			var friendly = CardPlayTestHelper.Board(game.Player1, "CS2_200");
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.PlayFromHand(game, "AV_316");
			Assert.Equal(3, friendly.Damage);
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.DeckZone, "AV_316t4") + CardPlayTestHelper.Count(game.Player1.GraveyardZone, "AV_316t4"));
			Assert.Equal(3, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_182"));
		}

		[Fact]
		public void RaynorRelaunchesAnActualStarshipWithoutASecondActivationPayment()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			CardPlayTestHelper.Board(game.Player1, "GDB_100");
			CardPlayTestHelper.PlayFromHand(game, "CS2_029", game.Player1.BoardZone[0]);
			Assert.True(game.Process(game.Player1.Options().Single(o => o.PlayerTaskType == PlayerTaskType.LAUNCH_STARSHIP)));
			var original = Assert.Single(game.Player1.BoardZone);
			CardPlayTestHelper.PassRound(game);
			CardPlayTestHelper.PlayFromHand(game, "SC_400");
			var relaunched = Assert.Single(game.Player1.BoardZone, m => m != original);
			Assert.Equal(original.Card.Id, relaunched.Card.Id);
			Assert.Equal(original.AttackDamage, relaunched.AttackDamage);
			Assert.Equal(original.BaseHealth, relaunched.BaseHealth);
			Assert.Equal(3, game.Player1.RemainingMana);
			var newPiece = CardPlayTestHelper.Board(game.Player1, "GDB_100");
			newPiece.Damage = 3;
			CardPlayTestHelper.PlayFromHand(game, "CS2_024", newPiece);
			Assert.Equal(original.Card.Id, StarshipMechanics.Construction(game.Player1).Card.Id);
		}

		[Fact]
		public void AlAkirDrawsFourDifferentKeywordMatches()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.SHAMAN);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_124", "EX1_008", "CS2_179", "GDB_105");
			CardPlayTestHelper.PlayFromHand(game, "WON_092h");
			Assert.Equal(4, game.Player1.HandZone.Count);
			Assert.Equal("CS2_182", Assert.Single(game.Player1.DeckZone).Card.Id);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(1, game.Player1.Hero[GameTag.DIVINE_SHIELD]);
			Assert.True(game.Player1.Hero.HasWindfury);
			Assert.Equal(2, game.Player1.Hero.AttackDamage);
			CardPlayTestHelper.EndTurn(game);
			Assert.False(game.Player1.Hero.HasWindfury);
			Assert.Equal(0, game.Player1.Hero.AttackDamage);
			Assert.Equal(1, game.Player1.Hero[GameTag.DIVINE_SHIELD]);
		}

		[Fact]
		public void RokaraSmashesTheDefenderIntoItsOwnHero()
		{
			var game = FixtureGameBuilder.NewGame(CardClass.WARRIOR);
			var enemy = CardPlayTestHelper.Board(game.Player2, "CS2_200");
			CardPlayTestHelper.PlayFromHand(game, "AV_202");
			Assert.Equal(10, game.Player1.Hero.Armor);
			CardPlayTestHelper.Attack(game, game.Player1.Hero, enemy);
			Assert.Equal(enemy.AttackDamage, game.Player2.Hero.Damage);
			Assert.Equal(1, game.Player1.Hero.Weapon.Durability);
		}

		[Theory]
		[InlineData("DRG_620", CardClass.SHAMAN, 2, 2, false)]
		[InlineData("DRG_620t2", CardClass.SHAMAN, 2, 4, false)]
		[InlineData("DRG_620t3", CardClass.SHAMAN, 2, 8, true)]
		[InlineData("DRG_600", CardClass.WARLOCK, 1, 0, false)]
		[InlineData("DRG_600t2", CardClass.WARLOCK, 2, 0, false)]
		[InlineData("DRG_600t3", CardClass.WARLOCK, 4, 0, true)]
		[InlineData("DRG_610", CardClass.ROGUE, 1, 0, false)]
		[InlineData("DRG_610t2", CardClass.ROGUE, 2, 0, false)]
		[InlineData("DRG_610t3", CardClass.ROGUE, 4, 0, true)]
		[InlineData("DRG_650", CardClass.WARRIOR, 1, 4, false)]
		[InlineData("DRG_650t2", CardClass.WARRIOR, 2, 4, false)]
		[InlineData("DRG_650t3", CardClass.WARRIOR, 4, 4, true)]
		public void GalakrondResolvesEachTier(string id, CardClass cls, int count, int amount, bool claw)
		{
			var game = FixtureGameBuilder.NewGame(cls);
			CardPlayTestHelper.Deck(game.Player1, "CS2_182", "CS2_182", "CS2_182", "CS2_182");
			CardPlayTestHelper.PlayFromHand(game, id);
			Assert.Equal(id, game.Player1.Hero.Card.Id);
			Assert.Equal(claw ? "DRG_238ht" : null, game.Player1.Hero.Weapon?.Card.Id);
			switch (cls)
			{
				case CardClass.SHAMAN:
					Assert.Equal(count, game.Player1.BoardZone.Count);
					Assert.All(game.Player1.BoardZone, m =>
					{
						Assert.True(m.IsRush);
						Assert.Equal(amount, m.AttackDamage);
						Assert.Equal(amount, m.BaseHealth);
					});
					break;
				case CardClass.WARLOCK:
					Assert.Equal(count, game.Player1.BoardZone.Count);
					Assert.All(game.Player1.BoardZone, m => Assert.True(m.Card.IsRace(Race.DEMON)));
					break;
				default:
					Assert.Equal(count, game.Player1.HandZone.Count);
					Assert.All(game.Player1.HandZone, card =>
					{
						Assert.Equal("CS2_182", card.Card.Id);
						if (cls == CardClass.ROGUE)
							Assert.Equal(0, card.Cost);
						else
						{
							var minion = Assert.IsType<Minion>(card);
							Assert.Equal(4 + amount, minion.AttackDamage);
							Assert.Equal(5 + amount, minion.BaseHealth);
						}
					});
					break;
			}
		}

		[Theory]
		[InlineData("DRG_620", CardClass.SHAMAN, "DRG_238t14t3", 1)]
		[InlineData("DRG_600", CardClass.WARLOCK, "DRG_238t12t2", 2)]
		public void GalakrondCanUseItsSummoningPower(string id, CardClass cardClass, string token, int count)
		{
			var game = FixtureGameBuilder.NewGame(cardClass);
			CardPlayTestHelper.PlayFromHand(game, id);
			CardPlayTestHelper.UseHeroPower(game);
			Assert.Equal(count, CardPlayTestHelper.Count(game.Player1.BoardZone, token));
		}

		internal static IPlayable Pick(Game game, int index)
		{
			var controller = game.CurrentPlayer;
			int id = controller.Choice.Choices[index];
			var option = controller.Options().OfType<ChooseTask>().Single(task => task.Choices.Single() == id);
			Assert.True(game.Process(option));
			return game.IdEntityDic[id];
		}
	}
}
