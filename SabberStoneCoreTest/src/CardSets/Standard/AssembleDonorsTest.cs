// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
	/// <summary>
	/// donors that the engine has no printed card for (their effect is synthesized from the text) and the
	/// conditional tops. Each effect runs through legal play; conditional tops are checked with the condition
	/// violated and satisfied, because self-composition cannot show a condition leaking across donors.
	/// </summary>
	public sealed class AssembleDonorsTest
	{
		private static Minion Self(Game g, string id) => CompositionEffectsTest.Play(g, id, id, id);

		private static Card FirstCard(System.Func<Card, bool> filter) =>
			Cards.FormatTypeCards(FormatType.FT_WILD).Where(filter).OrderBy(c => c.Id, System.StringComparer.Ordinal).First();

		private static IPlayable Held(Game g, Card card)
		{
			IPlayable p = Entity.FromCard(g.Player1, card);
			g.Player1.HandZone.Add(p);
			return p;
		}

		// A conditional Battlecry top with the "gain +3/+3" bottom of Chillwind-style donor CORE_BAR_313: the buff must
		// follow the top's own condition, violated and satisfied.
		private static void AssertBuffFollowsTop(string top, System.Action<Game> violate, System.Action<Game> satisfy,
			CardClass hero = CardClass.MAGE)
		{
			Card template = Templates().Single(c => c.Id == "END_026");
			Game no = FixtureGameBuilder.NewGame(hero, CardClass.PRIEST);
			violate?.Invoke(no);
			Minion plain = CompositionEffectsTest.Play(no, "END_026", top, "CORE_BAR_313");
			Assert.Equal(template[GameTag.ATK], plain.AttackDamage);
			Assert.Equal(template.Health, plain.Health);

			Game yes = FixtureGameBuilder.NewGame(hero, CardClass.PRIEST);
			satisfy.Invoke(yes);
			Minion buffed = CompositionEffectsTest.Play(yes, "END_026", top, "CORE_BAR_313");
			Assert.Equal(template[GameTag.ATK] + 3, buffed.AttackDamage);
			Assert.Equal(template.Health + 3, buffed.Health);
		}

		private static Card[] Templates() => (Card[])typeof(Game).Assembly
			.GetType("SabberStoneCore.CardSets.Standard.AssembleTemplates", true)
			.GetMethod("GetCards", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);

		[Fact]
		public void HoldingDragonTop_ChecksTheHandAtPlayTime() => AssertBuffFollowsTop("EDR_457", null,
			g => Held(g, FirstCard(c => c.Type == CardType.MINION && c.IsRace(Race.DRAGON) && c.Cost <= 4)));

		[Fact]
		public void ControlAnotherMechTop_NeedsAnotherMechOnTheBoard() => AssertBuffFollowsTop("CORE_LOE_039", null,
			g => g.Player1.BoardZone.Add((Minion)Entity.FromCard(g.Player1,
				FirstCard(c => c.Type == CardType.MINION && c.IsRace(Race.MECHANICAL) && c.Cost <= 3 && c.Power == null))));

		[Fact]
		public void RestoredHealthTop_WithSwordBottom_EquipsOnlyAfterAHeal()
		{
			Game no = FixtureGameBuilder.NewGame();
			CompositionEffectsTest.Play(no, "END_026", "CORE_BAR_313", "EDR_457");
			Assert.Single(no.Player1.BoardZone);
			Assert.Null(no.Player1.Hero.Weapon);

			Game yes = FixtureGameBuilder.NewGame();
			yes.Player1.Hero.Damage = 5;
			CardPlayTestHelper.PlayFromHand(yes, "CS2_007", yes.Player1.Hero);
			CompositionEffectsTest.Play(yes, "END_026", "CORE_BAR_313", "EDR_457");
			Assert.NotNull(yes.Player1.Hero.Weapon);
			Assert.Equal(2, yes.Player1.Hero.Weapon.Card[GameTag.ATK]);
		}

		[Fact]
		public void RagingFelscreamer_NextDemonCostsTwoLess_OnlyOnce()
		{
			Game g = FixtureGameBuilder.NewGame();
			Card demon = FirstCard(c => c.Type == CardType.MINION && c.IsRace(Race.DEMON) && c.Cost >= 4 && c.Cost <= 6);
			Card other = FirstCard(c => c.Type == CardType.MINION && !c.IsRace(Race.DEMON) && c.Cost >= 4 && c.Cost <= 6);
			IPlayable first = Held(g, demon), second = Held(g, demon), plain = Held(g, other);
			int cost = first.Cost;
			Self(g, "BT_416");
			Assert.Equal(cost - 2, first.Cost);
			Assert.Equal(other.Cost, plain.Cost);
			g.Player1.UsedMana = 0;
			g.Player1.BaseMana = 10;
			CardPlayTestHelper.Play(g, first);
			Assert.Equal(cost, second.Cost);
		}

		[Fact]
		public void LohTheLivingLegend_MinionsCostFive_SpellsDoNot()
		{
			Game g = FixtureGameBuilder.NewGame();
			Card cheap = FirstCard(c => c.Type == CardType.MINION && c.Cost == 1 && c.Collectible);
			Card spell = FirstCard(c => c.Type == CardType.SPELL && c.Cost == 1 && c.Collectible);
			IPlayable minion = Held(g, cheap), cast = Held(g, spell);
			Self(g, "TLC_257");
			Assert.Equal(5, minion.Cost);
			Assert.Equal(spell.Cost, cast.Cost);
		}

		[Fact]
		public void CultNeophyte_TaxesOnlyTheOpponentsSpellsOnTheirNextTurn()
		{
			Game g = FixtureGameBuilder.NewGame();
			Card spell = FirstCard(c => c.Type == CardType.SPELL && c.Cost == 1 && c.Collectible);
			Self(g, "SCH_713");
			IPlayable theirs = Entity.FromCard(g.Player2, spell);
			g.Player2.HandZone.Add(theirs);
			IPlayable mine = Held(g, spell);
			Assert.Equal(spell.Cost, mine.Cost);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(spell.Cost + 1, theirs.Cost);
			CardPlayTestHelper.EndTurn(g);
			Assert.Equal(spell.Cost, theirs.Cost);
		}

		[Fact]
		public void AmberWarden_DeathrattleSummonsOneMinionFromThePast()
		{
			Game g = FixtureGameBuilder.NewGame();
			Minion warden = Self(g, "TIME_052");
			Assert.True(warden.HasTaunt);
			FixtureGameBuilder.Kill(g, warden);
			var standard = Cards.AllStandard.ToHashSet();
			Assert.DoesNotContain(g.Player1.BoardZone, m => m.Card.Id == "TIME_052");
			// The summoned minion may itself summon more (Battlecry/Deathrattle tokens), so look at the first one.
			Minion summoned = g.Player1.BoardZone.First();
			Assert.DoesNotContain(summoned.Card, standard);
			Assert.Contains(summoned.Card, Cards.AllWild);
		}

		[Fact]
		public void FadingMemory_DeathrattleGetsAFiveCostMinionFromThePast()
		{
			Game g = FixtureGameBuilder.NewGame();
			Minion memory = Self(g, "TIME_040");
			int hand = g.Player1.HandZone.Count;
			FixtureGameBuilder.Kill(g, memory);
			Assert.Equal(hand + 1, g.Player1.HandZone.Count);
			IPlayable got = g.Player1.HandZone.Last();
			Assert.Equal(CardType.MINION, got.Card.Type);
			Assert.Equal(5, got.Card.Cost);
			Assert.DoesNotContain(got.Card, Cards.AllStandard.ToHashSet());
		}

		[Fact]
		public void Hematurge_WithoutCorpse_DoesNothing_WithCorpse_SpendsOneAndDiscoversBloodRune()
		{
			Game none = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT, CardClass.PRIEST);
			Self(none, "RLK_066");
			Assert.Null(none.Player1.Choice);

			Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT, CardClass.PRIEST);
			g.Player1.GainCorpses(3);
			Self(g, "RLK_066");
			Assert.Equal(2, g.Player1.Corpses);
			Card[] choices = CardPlayTestHelper.ChoiceCards(g);
			Assert.Equal(3, choices.Length);
			Assert.All(choices, c => Assert.True(c[GameTag.COST_BLOOD] > 0));
		}

		[Fact]
		public void WrathspikeBrute_DealsOneToEveryEnemyAfterItIsAttacked()
		{
			Game g = FixtureGameBuilder.NewGame();
			Minion brute = Self(g, "BT_510");
			Minion bystander = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			Minion attacker = CardPlayTestHelper.Board(g.Player2, "CS2_231");
			CardPlayTestHelper.EndTurn(g);
			attacker.IsExhausted = false;
			CardPlayTestHelper.Attack(g, attacker, brute);
			Assert.Equal(29, g.Player2.Hero.Health);
			Assert.Equal(1, bystander.Damage);
		}

		[Fact]
		public void TwistedWebweaver_DrawsOnlyForAMinionAlreadyPlayed()
		{
			Game g = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Deck(g.Player1, "CS2_182", "CS2_182", "CS2_182");
			Self(g, "EDR_540");
			int deck = g.Player1.DeckZone.Count;
			CardPlayTestHelper.PlayFromHand(g, "CS2_231");
			Assert.Equal(deck, g.Player1.DeckZone.Count);
			CardPlayTestHelper.PlayFromHand(g, "CS2_231");
			Assert.Equal(deck - 1, g.Player1.DeckZone.Count);
			CardPlayTestHelper.PlayFromHand(g, "CS2_182");
			Assert.Equal(deck - 1, g.Player1.DeckZone.Count);
		}

		[Fact]
		public void EmberrootDestroyer_HitsAnEnemyMinionOnlyWhenTheHeroIsDamagedOnYourTurn()
		{
			Game g = FixtureGameBuilder.NewGame();
			Self(g, "FIR_955");
			Minion enemy = CardPlayTestHelper.Board(g.Player2, "CS2_182");
			CardPlayTestHelper.PlayFromHand(g, "CS2_008", g.Player1.Hero);
			Assert.Equal(3, enemy.Damage);

			Game opp = FixtureGameBuilder.NewGame();
			Self(opp, "FIR_955");
			Minion target = CardPlayTestHelper.Board(opp.Player2, "CS2_182");
			CardPlayTestHelper.EndTurn(opp);
			CardPlayTestHelper.PlayFromHand(opp, "CS2_008", opp.Player1.Hero);
			Assert.Equal(0, target.Damage);
		}

		[Fact]
		public void ManifestedTimeways_DealsDamageToAllEnemiesOnlyWithAnAura()
		{
			Game plain = FixtureGameBuilder.NewGame();
			Minion foe = CardPlayTestHelper.Board(plain.Player2, "CS2_182");
			Self(plain, "TIME_019");
			Assert.Equal(0, foe.Damage);
			Assert.Equal(30, plain.Player2.Hero.Health);

			Game aura = FixtureGameBuilder.NewGame();
			CardPlayTestHelper.Board(aura.Player1, "CS2_222");
			Minion enemy = CardPlayTestHelper.Board(aura.Player2, "CS2_182");
			Self(aura, "TIME_019");
			Assert.Equal(3, enemy.Damage);
			Assert.Equal(27, aura.Player2.Hero.Health);
		}

		[Fact]
		public void CorpseTop_SpendsACorpseBeforeTheBottomEffect()
		{
			Game g = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT, CardClass.PRIEST);
			CardPlayTestHelper.Deck(g.Player1, "CS2_182", "CS2_182");
			// Hematurge's top with a draw bottom: no corpse, no draw; one corpse, one draw and one corpse fewer.
			CompositionEffectsTest.Play(g, "RLK_066", "RLK_066", "END_026");
			Assert.Equal(2, g.Player1.DeckZone.Count);
			Game paid = FixtureGameBuilder.NewGame(CardClass.DEATHKNIGHT, CardClass.PRIEST);
			CardPlayTestHelper.Deck(paid.Player1, "CS2_182", "CS2_182");
			paid.Player1.GainCorpses(1);
			CompositionEffectsTest.Play(paid, "RLK_066", "RLK_066", "END_026");
			Assert.Equal(0, paid.Player1.Corpses);
		}
	}
}
