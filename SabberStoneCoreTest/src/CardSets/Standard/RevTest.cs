// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// Public-path checks for the Revendreth and Lich King rows: obtain a legal
    /// action from Options(), process it, and assert the resulting game state.
    /// </summary>
    public sealed class RevTest
    {
        private const GameTag ImpMarker = (GameTag)1965;

        private static void PutSecret(Controller controller, string id)
        {
            Entity.FromCard(controller, Cards.FromId(id), zone: controller.SecretZone);
        }

        private static bool HasAnyKeyword(Minion minion) =>
            minion.HasDivineShield || minion.HasLifeSteal || minion.IsRush || minion.HasTaunt;

        [Fact]
        public void PartyCrasher_ThrowsAHandMinionAndForcesItsAttack()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.PRIEST);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion thrown = Assert.IsType<Minion>(CardPlayTestHelper.Hand(game, "CS2_182"));
            int enemyHealth = enemy.Health;
            int thrownAttack = thrown.AttackDamage;
            IPlayable crasher = CardPlayTestHelper.Hand(game, "REV_370");

            CardPlayTestHelper.Play(game, crasher, enemy);

            Assert.IsType<BoardZone>(thrown.Zone);
            Assert.Equal(Math.Max(0, enemyHealth - thrownAttack), enemy.Health);
            Assert.True(thrown.IsExhausted);
        }

        [Fact]
        public void VileLibrary_GivesTheBaseBuffAndRepeatsForEachImp()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK, CardClass.PRIEST);
            Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion imp = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            imp[ImpMarker] = 1;
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            int attack = target.AttackDamage;
            int health = target.Health;
            Location library = Assert.IsType<Location>(CardPlayTestHelper.PlayFromHand(game, "REV_371"));

            Assert.Contains(game.CurrentPlayer.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
                ReferenceEquals(option.Source, library) && ReferenceEquals(option.Target, target));
            Assert.DoesNotContain(game.CurrentPlayer.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
                ReferenceEquals(option.Source, library) && ReferenceEquals(option.Target, enemy));

            LocationAndEnchantFixture.Activate(game, library, target);

            Assert.Equal(attack + 2, target.AttackDamage);
            Assert.Equal(health + 2, target.Health);
        }

        [Fact]
        public void LadyDarkvein_SummonsTwoShadesHoldingTheLastShadowSpell()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK, CardClass.PRIEST);
            CardPlayTestHelper.Deck(game.Player1, "CS2_029");
            CardPlayTestHelper.PlayFromHand(game, "REV_938");
            IPlayable lady = CardPlayTestHelper.Hand(game, "REV_373");

            CardPlayTestHelper.Play(game, lady);

            Minion[] shades = game.Player1.BoardZone.Where(m => m.Card.Id == "REV_373t").ToArray();
            Assert.Equal(2, shades.Length);
            Assert.All(shades, shade => Assert.Contains(shade.AppliedEnchantments ?? new System.Collections.Generic.List<Enchantment>(),
                enchantment => enchantment.Card.Id == "REV_373e" && enchantment.ScriptTag1 == Cards.FromId("REV_938").AssetId));
        }

        [Fact]
        public void InvitationCourier_CopiesAnAddedCardFromAnotherClass()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PRIEST, CardClass.MAGE);
            CardPlayTestHelper.Clear(game.Player2.HandZone);
            CardPlayTestHelper.Hand(game, "CS2_029", game.Player2);
            IPlayable courier = CardPlayTestHelper.Hand(game, "REV_377");
            CardPlayTestHelper.Play(game, courier);
            IPlayable mindVision = CardPlayTestHelper.Hand(game, "CS2_003");

            CardPlayTestHelper.Play(game, mindVision);

            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_029"));
        }

        [Fact]
        public void SinfulBrand_DamagingTheBrandedMinionDamagesItsEnemyHero()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.DEMONHUNTER, CardClass.PRIEST);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            Minion attacker = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            IPlayable brand = CardPlayTestHelper.Hand(game, "REV_506");
            CardPlayTestHelper.Play(game, brand, enemy);
            int heroDamage = game.Player2.Hero.Damage;

            CardPlayTestHelper.Attack(game, attacker, enemy);

            Assert.Equal(heroDamage + 1, game.Player2.Hero.Damage);
        }

        [Fact]
        public void KelThuzad_ResurrectsVolatileSkeletonsWithoutErasingTheirHistory()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.PRIEST);
            Minion skeleton = CardPlayTestHelper.Board(game.Player1, "REV_845");
            FixtureGameBuilder.Kill(game, skeleton);
            Assert.Contains(game.Player1.GraveyardZone, card => card.Card.Id == "REV_845");
            IPlayable kelthuzad = CardPlayTestHelper.Hand(game, "REV_514");

            CardPlayTestHelper.Play(game, kelthuzad);

            Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "REV_845"));
            Assert.Contains(game.Player1.GraveyardZone, card => card.Card.Id == "REV_845");
        }

        [Fact]
        public void SinstoneGraveyard_CountsCardsPlayedBeforeTheLocationThisTurn()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE, CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "CS2_182");
            Location graveyard = Assert.IsType<Location>(CardPlayTestHelper.PlayFromHand(game, "REV_750"));

            LocationAndEnchantFixture.Activate(game, graveyard);

            Minion ghost = Assert.Single(game.Player1.BoardZone, m => m.Card.Id == "REV_750t2");
            Assert.Equal(2, ghost.AttackDamage);
            Assert.Equal(2, ghost.Health);
        }

        [Fact]
        public void PrivateEye_ComboCastsTwoSecretsFromTheDeck()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE, CardClass.PRIEST);
            CardPlayTestHelper.Deck(game.Player1, "EX1_287", "EX1_294");
            CardPlayTestHelper.PlayFromHand(game, "CS2_182");
            CardPlayTestHelper.PlayFromHand(game, "REV_826");

            Assert.Equal(2, game.Player1.SecretZone.Count);
            Assert.DoesNotContain(game.Player1.DeckZone, card => card.Card.IsSecret);
        }

        [Fact]
        public void DispossessedSoul_WithALocationDiscoversACardFromTheDeck()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE, CardClass.PRIEST);
            CardPlayTestHelper.Board(game.Player1, "REV_750");
            CardPlayTestHelper.Deck(game.Player1, "CS2_182");
            IPlayable soul = CardPlayTestHelper.Hand(game, "REV_901");

            CardPlayTestHelper.Play(game, soul);

            Assert.Equal(new[] { "CS2_182" }, CardPlayTestHelper.ChoiceCards(game).Select(card => card.Id).ToArray());
            CardPlayTestHelper.Pick(game);
            Assert.Contains(game.Player1.HandZone, card => card.Card.Id == "CS2_182");
        }

        [Fact]
        public void CreepyPainting_BecomesACopyOfAnotherMinionThatDies()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.PRIEST);
            Minion painting = CardPlayTestHelper.Board(game.Player1, "REV_916");
            Minion attacker = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            Minion victim = CardPlayTestHelper.Board(game.Player2, "REV_750t2");

            CardPlayTestHelper.Attack(game, attacker, victim);

            Assert.Equal("REV_750t2", painting.Card.Id);
            Assert.IsType<GraveyardZone>(victim.Zone);
        }

        [Fact]
        public void ConvincingDisguise_TransformsTheTargetIntoAMinionTwoCostsHigher()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN, CardClass.PRIEST);
            Minion target = CardPlayTestHelper.Board(game.Player1, "CS2_182");
            int originalCost = target.Cost;
            string originalId = target.Card.Id;
            IPlayable disguise = CardPlayTestHelper.Hand(game, "REV_920");

            CardPlayTestHelper.Play(game, disguise, target);

            Assert.Equal(originalCost + 2, target.Cost);
            Assert.NotEqual(originalId, target.Card.Id);
            Assert.Equal(CardType.MINION, target.Card.Type);
        }

        [Fact]
        public void BaronessVashj_SummonsTheWouldBeTransformationBesideHer()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN, CardClass.PRIEST);
            Minion vashj = CardPlayTestHelper.Board(game.Player1, "REV_925");
            IPlayable disguise = CardPlayTestHelper.Hand(game, "REV_920");

            CardPlayTestHelper.Play(game, disguise, vashj);

            Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Id == "REV_925");
            Assert.Contains(game.Player1.BoardZone, minion => minion.Card.Type == CardType.MINION && minion.Cost == 6 &&
                minion.Card.Id != "REV_925");
        }

        [Fact]
        public void ServiceBell_DrawsEveryCopyOfTheDiscoveredClassCard()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN, CardClass.PRIEST);
            CardPlayTestHelper.Deck(game.Player1, "CS2_093", "CS2_093", "CS2_182");
            IPlayable bell = CardPlayTestHelper.Hand(game, "REV_948");

            CardPlayTestHelper.Play(game, bell);

            Assert.All(CardPlayTestHelper.ChoiceCards(game), card => Assert.Equal(CardClass.PALADIN, card.Class));
            CardPlayTestHelper.Pick(game);
            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.HandZone, "CS2_093"));
            Assert.DoesNotContain(game.Player1.DeckZone, card => card.Card.Id == "CS2_093");
        }

        [Fact]
        public void GhastlyGravedigger_ChoosesAndShufflesTheSelectedOpponentCard()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.ROGUE, CardClass.PRIEST);
            CardPlayTestHelper.Clear(game.Player2.HandZone);
            PutSecret(game.Player1, "EX1_128");
            IPlayable first = CardPlayTestHelper.Hand(game, "CS2_182", game.Player2);
            IPlayable second = CardPlayTestHelper.Hand(game, "CS2_029", game.Player2);
            IPlayable gravedigger = CardPlayTestHelper.Hand(game, "REV_959");

            CardPlayTestHelper.Play(game, gravedigger);

            Assert.Equal(2, CardPlayTestHelper.ChoiceCards(game).Length);
            int secondIndex = CardPlayTestHelper.ChoiceCards(game).ToList().FindIndex(card => card.Id == second.Card.Id);
            CardPlayTestHelper.Pick(game, secondIndex);
            Assert.Same(game.Player2.HandZone, first.Zone);
            Assert.IsType<DeckZone>(second.Zone);
            Assert.Contains(second, game.Player2.DeckZone);
        }

        [Fact]
        public void ElitistSnob_GainsARandomKeywordForEachPaladinCardInHand()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.PALADIN, CardClass.PRIEST);
            CardPlayTestHelper.Hand(game, "CS2_093");
            CardPlayTestHelper.Hand(game, "CS2_093");
            IPlayable snobCard = CardPlayTestHelper.Hand(game, "REV_961");

            Minion snob = Assert.IsType<Minion>(snobCard);
            CardPlayTestHelper.Play(game, snobCard);

            Assert.True(HasAnyKeyword(snob));
        }

        [Fact]
        public void IncorporealCorporal_DiesAfterItsPublicAttack()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.PRIEST);
            Minion corporal = CardPlayTestHelper.Board(game.Player1, "RLK_117");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");

            CardPlayTestHelper.Attack(game, corporal, enemy);

            Assert.IsType<GraveyardZone>(corporal.Zone);
        }

        [Fact]
        public void DrakkariEmbalmer_GivesAFriendlyUndeadReborn()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.PRIEST);
            Minion undead = CardPlayTestHelper.Board(game.Player1, "RLK_909t");
            IPlayable embalmer = CardPlayTestHelper.Hand(game, "RLK_119");

            CardPlayTestHelper.Play(game, embalmer, undead);

            Assert.Equal(1, undead[GameTag.REBORN]);
        }

        [Fact]
        public void SilvermoonArcanist_GivesTwoSpellDamageAndForbidsHeroTargetsThisTurn()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.PRIEST);
            CardPlayTestHelper.PlayFromHand(game, "RLK_218");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            IPlayable fireball = CardPlayTestHelper.Hand(game, "CS2_029");

            Assert.Equal(2, game.Player1.CurrentSpellPower);
            Assert.Null(CardPlayTestHelper.PlayOption(game, fireball, game.Player2.Hero));
            Assert.NotNull(CardPlayTestHelper.PlayOption(game, fireball, enemy));
        }

        [Fact]
        public void AmorphousSlime_DiscardedUndeadReturnsAsACopyOnDeath()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.WARLOCK, CardClass.PRIEST);
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            enemy.AttackDamage = 10;
            CardPlayTestHelper.Hand(game, "RLK_909t");
            IPlayable slimeCard = CardPlayTestHelper.Hand(game, "RLK_540");
            Minion slime = Assert.IsType<Minion>(slimeCard);
            CardPlayTestHelper.Play(game, slimeCard);
            Assert.Contains(game.Player1.GraveyardZone, card => card.Card.Id == "RLK_909t");

            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.Attack(game, enemy, slime);

            Assert.Equal(1, CardPlayTestHelper.Count(game.Player1.BoardZone, "RLK_909t"));
        }

        [Fact]
        public void Rotgill_AttachedDeathrattleBuffsFriendlyMinionsWhenItTriggers()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN, CardClass.PRIEST);
            Minion victim = CardPlayTestHelper.Board(game.Player1, "REV_750t2");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            enemy.AttackDamage = 10;
            IPlayable rotgillCard = CardPlayTestHelper.Hand(game, "RLK_550");
            CardPlayTestHelper.Play(game, rotgillCard);
            Minion rotgill = Assert.IsType<Minion>(game.Player1.BoardZone.Single(m => m.Card.Id == "RLK_550"));
            int attack = rotgill.AttackDamage;
            int health = rotgill.Health;

            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.Attack(game, enemy, victim);

            Assert.Equal(attack + 1, rotgill.AttackDamage);
            Assert.Equal(health + 1, rotgill.Health);
        }

        [Fact]
        public void UnlivingChampion_SummonsTwoZombiesAfterAnUndeadDiedSinceTheLastTurn()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.SHAMAN, CardClass.PRIEST);
            Minion undead = CardPlayTestHelper.Board(game.Player1, "RLK_909t");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            enemy.AttackDamage = 10;

            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.Attack(game, enemy, undead);
            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.PlayFromHand(game, "RLK_552");

            Assert.Equal(2, CardPlayTestHelper.Count(game.Player1.BoardZone, "RLK_909t"));
        }

        [Fact]
        public void Bonelord_FirstCardOnTheNextTurnCostsZero()
        {
            Game game = CardPlayTestHelper.NewGame(CardClass.MAGE, CardClass.PRIEST);
            Minion bonelord = CardPlayTestHelper.Board(game.Player1, "RLK_591");
            Minion enemy = CardPlayTestHelper.Board(game.Player2, "CS2_182");
            enemy.AttackDamage = 10;

            CardPlayTestHelper.EndTurn(game);
            CardPlayTestHelper.Attack(game, enemy, bonelord);
            CardPlayTestHelper.EndTurn(game);
            IPlayable frostbolt = CardPlayTestHelper.Hand(game, "CS2_024");

            Assert.Equal(0, frostbolt.Cost);
            CardPlayTestHelper.Play(game, frostbolt, game.Player2.Hero);
            IPlayable next = CardPlayTestHelper.Hand(game, "CS2_024");
            Assert.Equal(2, next.Cost);
        }
    }
}
