// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using Generic = SabberStoneCore.Actions.Generic;
using WeaponEntity = SabberStoneCore.Model.Entities.Weapon;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// acceptance tests for the weapon/location trigger family:
    /// effects bound to a phase of the turn (the hero's own attack resolving, and a
    /// location's activation consuming durability).
    ///
    /// Every test drives the public path only: Controller.Options() -> Game.Process()
    /// -> observable state. Task.Process / AddAll are never called directly, and no
    /// random pool, Discover or per-turn history is arranged.
    ///
    /// Each weapon root carries both branches of its trigger: an attack that resolves
    /// (effect observable) and a turn on which no hero attack happens (effect absent).
    /// Without the second branch an always-on effect would pass, because the trigger
    /// seam and the printed stats would still look right.
    /// </summary>
    public sealed class WeaponsLocationsTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.WARRIOR,
            CardClass opponentClass = CardClass.MAGE)
        {
            var game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = playerClass,
                Player2HeroClass = opponentClass,
                FillDecks = true,
                FillDecksPredictably = true,
                Shuffle = false
            });
            game.StartGame();
            game.Player1.BaseMana = 10;
            game.Player2.BaseMana = 10;
            return game;
        }

        private static IPlayable InHand(Game game, string id, int cost)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            Assert.Equal(cost, card.Cost);
            return Generic.DrawCard(game.Player1, card);
        }

        private static PlayerTask Option(Game game, IPlayable source)
        {
            return game.Player1.Options().FirstOrDefault(option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, source));
        }

        private static void Play(Game game, IPlayable source)
        {
            PlayerTask task = Option(game, source);
            Assert.NotNull(task);
            Assert.True(game.Process(task));
        }

        /// <summary>
        /// Plays a weapon through the public path and returns the equipped entity, so
        /// every assertion reads the live weapon rather than the card row.
        /// </summary>
        private static WeaponEntity Equip(Game game, string id, int cost)
        {
            Play(game, InHand(game, id, cost));
            WeaponEntity weapon = game.Player1.Hero.Weapon;
            Assert.NotNull(weapon);
            Assert.Equal(id, weapon.Card.Id);
            return weapon;
        }

        /// <summary>
        /// Resolves one real hero attack against the opponent's hero through the
        /// public path. The weapon deals its printed Attack, and the engine raises
        /// Hero.AfterAttackTrigger at the end of the attack, which is what these
        /// roots bind to.
        /// </summary>
        private static void HeroAttackOpponentHero(Game game)
        {
            PlayerTask task = game.Player1.Options().FirstOrDefault(option =>
                option.PlayerTaskType == PlayerTaskType.HERO_ATTACK &&
                ReferenceEquals(option.Target, game.Player2.Hero));
            Assert.NotNull(task);
            Assert.True(game.Process(task));
        }

        /// <summary>
        /// Fixture minion with printed stats distinct enough that a buff is visible as
        /// a change over its own values.
        /// </summary>
        private static Minion Summon(Controller controller, int attack, int health)
        {
            Card card = Cards.FromId("CS2_200");
            var minion = (Minion)Entity.FromCard(controller, card, zone: controller.BoardZone);
            minion.AttackDamage = attack;
            minion.BaseHealth = health;
            minion.Health = health;
            return minion;
        }

        private static Minion OnBoard(Game game, bool friendly, int attack, int health)
            => Summon(friendly ? game.Player1 : game.Player2, attack, health);

        /// <summary>
        /// Effective remaining Health. Character.Health is BaseHealth - Damage, so it
        /// is already the remaining Health and must not have Damage added again.
        /// </summary>
        private static int EffectiveHealth(ICharacter character) => character.Health;

        // ---------------------------------------------------------------
        // weapon-after-hero-attack
        // ---------------------------------------------------------------

        [Fact]
        public void SCH_622()
        {
            Game game = CreateGame(CardClass.ROGUE);
            WeaponEntity weapon = Equip(game, "SCH_622", 3);
            // Printed 1/4: the buff has to be visible as a rise from 1, not a SET to 1.
            Assert.Equal(1, weapon.AttackDamage);
            Assert.Equal(4, weapon.Durability);

            HeroAttackOpponentHero(game);

            Assert.Equal(2, weapon.AttackDamage);
            // The weapon swung, so it lost exactly one of its four Durability: the
            // engine applies `hero.Weapon.Damage += 1` per hero attack and
            // Weapon.Durability is DURABILITY - DAMAGE. The +1 Attack effect itself
            // does not touch Durability -- the swing does.
            Assert.Equal(3, weapon.Durability);
            // The weapon really swung: the opponent hero took the printed 1 Attack.
            Assert.Equal(29, EffectiveHealth(game.Player2.Hero));
        }

        [Fact]
        public void SCH_622_NoAttackNoBuff()
        {
            Game game = CreateGame(CardClass.ROGUE);
            WeaponEntity weapon = Equip(game, "SCH_622", 3);

            // No hero attack this turn, so the trigger never fires.
            Assert.Equal(1, weapon.AttackDamage);
            Assert.Equal(30, EffectiveHealth(game.Player2.Hero));
        }

        [Fact]
        public void TTN_467()
        {
            Game game = CreateGame();
            Equip(game, "TTN_467", 4);
            Assert.Equal(0, game.Player1.Hero.Armor);

            HeroAttackOpponentHero(game);

            Assert.Equal(4, game.Player1.Hero.Armor);
        }

        [Fact]
        public void TTN_467_NoAttackNoArmor()
        {
            Game game = CreateGame();
            Equip(game, "TTN_467", 4);

            Assert.Equal(0, game.Player1.Hero.Armor);
        }

        [Fact]
        public void TOY_358()
        {
            Game game = CreateGame(CardClass.HUNTER);
            Equip(game, "TOY_358", 2);
            Assert.Empty(game.Player1.BoardZone);

            HeroAttackOpponentHero(game);

            Minion hound = Assert.Single(game.Player1.BoardZone);
            Assert.Equal("TOY_358t", hound.Card.Id);
            Assert.Equal(1, hound.AttackDamage);
            Assert.Equal(1, EffectiveHealth(hound));
        }

        [Fact]
        public void TOY_358_NoAttackNoSummon()
        {
            Game game = CreateGame(CardClass.HUNTER);
            Equip(game, "TOY_358", 2);

            Assert.Empty(game.Player1.BoardZone);
        }

        [Fact]
        public void TLC_478()
        {
            Game game = CreateGame();
            Equip(game, "TLC_478", 3);
            Minion friendly = OnBoard(game, true, 2, 3);
            Minion enemy = OnBoard(game, false, 2, 4);
            Minion bigEnemy = OnBoard(game, false, 2, 5);

            HeroAttackOpponentHero(game);

            // "all minions" is both boards. DamageTask sets Damage, so each surviving minion
            // carries exactly 1 cumulative damage -- not 1 added to a prior value.
            Assert.Equal(1, friendly.Damage);
            Assert.Equal(2, EffectiveHealth(friendly));
            Assert.Equal(1, enemy.Damage);
            Assert.Equal(3, EffectiveHealth(enemy));
            // A 2/5 survives 1 damage, so the axe is not silently lethal on anything.
            Assert.Equal(1, bigEnemy.Damage);
            Assert.Equal(4, EffectiveHealth(bigEnemy));
            // Heroes are not minions and take no part of this -- the opponent hero took
            // only the weapon's own printed 2 Attack from the swing.
            Assert.Equal(28, EffectiveHealth(game.Player2.Hero));
        }

        [Fact]
        public void TLC_478_NoAttackNoDamage()
        {
            Game game = CreateGame();
            Equip(game, "TLC_478", 3);
            Minion friendly = OnBoard(game, true, 2, 3);
            Minion enemy = OnBoard(game, false, 2, 4);

            Assert.Equal(0, friendly.Damage);
            Assert.Equal(0, enemy.Damage);
            Assert.Equal(30, EffectiveHealth(game.Player2.Hero));
        }

        [Fact]
        public void WORK_016()
        {
            Game game = CreateGame(CardClass.DEMONHUNTER);
            Equip(game, "WORK_016", 3);
            Assert.Equal(30, EffectiveHealth(game.Player1.Hero));

            HeroAttackOpponentHero(game);

            // "your hero" is the hero that swings, not the one that was attacked. It takes
            // 3 from Infernal Stapler on top of the 3 its own weapon swing dealt.
            Assert.Equal(27, EffectiveHealth(game.Player1.Hero));
            // The opponent hero took only the weapon's printed 3 Attack.
            Assert.Equal(27, EffectiveHealth(game.Player2.Hero));
        }

        [Fact]
        public void WORK_016_NoAttackNoDamage()
        {
            Game game = CreateGame(CardClass.DEMONHUNTER);
            Equip(game, "WORK_016", 3);

            Assert.Equal(30, EffectiveHealth(game.Player1.Hero));
        }

        // ---------------------------------------------------------------
        // location-activation
        // ---------------------------------------------------------------

        /// <summary>
        /// Plays a location through the public path and returns the board entity.
        /// Locations are played as ordinary cards; their effect resolves only on a
        /// later ActivateLocationTask, which this helper does not perform.
        ///
        /// The lookup enumerates the zone itself rather than GetAll(): a location
        /// prints UNTOUCHABLE, and BoardZone.GetAll filters untouchables out (the
        /// dormant/untouchable guard in BoardZone.GetAll). Enumerating the zone
        /// directly is also how Controller.Options() finds locations to activate.
        /// </summary>
        private static Location PlayLocation(Game game, string id, int cost)
        {
            Play(game, InHand(game, id, cost));
            return Assert.IsType<Location>(
                game.Player1.BoardZone.Single(m => m.Card.Id == id));
        }

        /// <summary>
        /// Runs one location activation against <paramref name="target"/> through the
        /// public path. Returns the option the engine itself offered, so the test
        /// cannot activate a location the rules would not have offered.
        /// </summary>
        private static PlayerTask ActivateLocation(Game game, Location location, Minion target)
        {
            PlayerTask task = game.Player1.Options().FirstOrDefault(option =>
                option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
                ReferenceEquals(option.Source, location) &&
                ReferenceEquals(option.Target, target));
            Assert.NotNull(task);
            Assert.True(game.Process(task));
            return task;
        }

        [Fact]
        public void REV_983()
        {
            Game game = CreateGame(CardClass.PALADIN);
            Location location = PlayLocation(game, "REV_983", 2);
            Assert.Equal(3, location.Durability);

            // A 5/7 is well off the printed 3/3 in both directions, so a SET is the
            // only outcome that can satisfy the card text.
            Minion target = OnBoard(game, true, 5, 7);
            ActivateLocation(game, location, target);

            Assert.Equal(3, target.AttackDamage);
            Assert.Equal(3, EffectiveHealth(target));
            // One activation consumes exactly one of the location's Durability.
            Assert.Equal(2, location.Durability);
        }

        [Fact]
        public void REV_983_ConsumesDurabilityPerActivation()
        {
            Game game = CreateGame(CardClass.PALADIN);
            Location location = PlayLocation(game, "REV_983", 2);
            Minion first = OnBoard(game, true, 5, 7);
            Minion second = OnBoard(game, true, 4, 6);

            ActivateLocation(game, location, first);
            Assert.Equal(2, location.Durability);

            // A second activation is not offered in the same turn: the engine puts the
            // location on a four-turn cooldown, so the effect must not run twice.
            Assert.DoesNotContain(game.Player1.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION &&
                ReferenceEquals(option.Source, location));

            // The untouched bystander is unchanged, which also shows the effect is
            // aimed at the activation target and not swept over the board.
            Assert.Equal(4, second.AttackDamage);
            Assert.Equal(6, EffectiveHealth(second));
        }

        [Fact]
        public void REV_290()
        {
            Game game = CreateGame(CardClass.PRIEST);
            Location location = PlayLocation(game, "REV_290", 3);
            Minion target = OnBoard(game, true, 1, 1);
            int handBefore = game.Player1.HandZone.Count;

            ActivateLocation(game, location, target);

            // +2/+1 on a 1/1.
            Assert.Equal(3, target.AttackDamage);
            Assert.Equal(2, EffectiveHealth(target));
            // "and draw a card" is the observable half that distinguishes this root
            // from a plain buff.
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
            Assert.Equal(2, location.Durability);
        }

        [Fact]
        public void REV_290_NoActivationNoEffect()
        {
            Game game = CreateGame(CardClass.PRIEST);
            PlayLocation(game, "REV_290", 3);
            Minion target = OnBoard(game, true, 1, 1);
            int handBefore = game.Player1.HandZone.Count;

            // A location plays as an ordinary card and resolves nothing on play.
            Assert.Equal(1, target.AttackDamage);
            Assert.Equal(1, EffectiveHealth(target));
            Assert.Equal(handBefore, game.Player1.HandZone.Count);
        }

        [Fact]
        public void REV_602()
        {
            Game game = CreateGame(CardClass.MAGE);
            Location location = PlayLocation(game, "REV_602", 3);
            Minion target = OnBoard(game, false, 3, 3);
            Assert.False(target.IsFrozen);

            ActivateLocation(game, location, target);

            // "Freeze a minion" -- the activation target is frozen.
            Assert.True(target.IsFrozen);
            // "Summon a 2/2 Volatile Skeleton" -- the real snapshot card REV_845.
            Minion skeleton = Assert.Single(game.Player1.BoardZone,
                m => m.Card.Id == "REV_845");
            Assert.Equal(2, skeleton.AttackDamage);
            Assert.Equal(2, EffectiveHealth(skeleton));
            Assert.Equal(2, location.Durability);
        }

        [Fact]
        public void REV_602_NoActivationNoFreezeOrSummon()
        {
            Game game = CreateGame(CardClass.MAGE);
            PlayLocation(game, "REV_602", 3);
            Minion target = OnBoard(game, false, 3, 3);

            Assert.False(target.IsFrozen);
            Assert.DoesNotContain(game.Player1.BoardZone, m => m.Card.Id == "REV_845");
        }
    }
}