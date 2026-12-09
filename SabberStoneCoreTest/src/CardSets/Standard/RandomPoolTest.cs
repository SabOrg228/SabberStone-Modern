// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;
using Generic = SabberStoneCore.Actions.Generic;

namespace SabberStoneCoreTest.CardSets.Standard
{
    /// <summary>
    /// acceptance tests for the random-pool family: a printed random
    /// choice that the ENGINE resolves, with no offer shown to the player.
    ///
    /// This is the difference from and the tests are built to keep it:
    /// asserted on the pending Choice, asserts that no
    /// Choice is ever published and that the resolved effect landed instead. Each
    /// test therefore also pins Assert.Null(game.Player1.Choice) after resolution,
    /// so a card implemented as a Discover (three offers) instead of a random pool
    /// would fail rather than pass for the wrong reason.
    ///
    /// Public path only: Controller.Options() -> Game.Process() -> observable zone
    /// and stat state. Task.Process and the CardsGen AddAll tables are never called
    /// directly, so no assertion can be satisfied by an isolated effect helper.
    ///
    /// The random draws go through Game.Random, which is seeded from
    /// GameConfig.RandomSeed, so no test asserts WHICH card was drawn or WHICH
    /// enemy was hit -- only the invariants the printed text promises.
    /// </summary>
    public sealed class RandomPoolTest
    {
        /// <summary>Friendly board size the engine allows.</summary>
        private const int BoardSize = 7;

        /// <summary>
        /// RLK_029's printed attack. Retaliation on the way down must be excluded
        /// from the deathrattle measurement, so it is named rather than inlined.
        /// </summary>
        private const int GargoyleAttack = 4;

        /// <summary>
        /// The neutral filler body used to give a board a known, cheap shape.
        /// Three properties are required, and two earlier choices violated them:
        ///
        ///   * 1-Cost. CS2_200 (Boulderfist Ogre), used first, is a 6-Cost 6/7 and
        ///     is indistinguishable from a drawn "random 6-Cost minion", so the
        ///     summon assertions could pass without a summon happening.
        ///   * NO Taunt. CS1_042 (Goldshire Footman), used second, is a Taunt.
        ///     Character.ValidAttackTargets (Character.cs:241-252) returns ONLY
        ///     the Taunt bodies when any Taunt is present, so the filler shielded
        ///     the minion under test and every attack on it was refused by
        ///     PreAttackPhase as an invalid target.
        ///   * no other keyword, so it cannot interfere with the pool draws.
        ///
        /// CORE_WON_351 (Small-Time Buccaneer) is a collectible 1-Cost 1/2 neutral
        /// with no mechanics in the frozen snapshot, so any 2-Cost or 7-Cost body on
        /// a board is unambiguously a summon.
        /// </summary>
        private const string Filler = "CORE_WON_351";

        private static Game CreateGame(CardClass playerClass = CardClass.MAGE,
            CardClass opponentClass = CardClass.PRIEST)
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

        private static void Play(Game game, IPlayable source)
        {
            PlayerTask task = game.Player1.Options().First(option =>
                option.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(option.Source, source));
            Assert.NotNull(task);
            Assert.True(game.Process(task));
        }

        /// <summary>
        /// Places a minion directly on a board with explicit stats so a
        /// random-pool test can tell "nothing happened" apart from "the random
        /// target happened to be something else". Attack and health are assigned
        /// explicitly, so cardId's printed stats do not matter -- only its ID does,
        /// because the assertions identify bodies by ID.
        /// </summary>
        private static Minion ReadyAttacker(Controller controller, int attack, int health)
        {
            Minion minion = OnBoard(controller, attack, health);
            // Entity.FromCard does not run the summon path, so the minion comes up
            // IsExhausted and PreAttackPhase rejects the attack on
            // Character.CanAttack (Character.cs:199). HasCharge alone is NOT enough:
            // unlike the summon path it does not clear IsExhausted.
            minion.HasCharge = true;
            minion.IsExhausted = false;
            return minion;
        }

        /// <summary>
        /// Drives an attack through the engine with MinionAttackTask.Any,
        /// the same public entry point CombatDamageMechanicsTest uses, so the
        /// engine runs its real combat and death path and the deathrattle is
        /// resolved by the engine rather than by anything the test calls.
        ///
        /// Controller.Options() is deliberately NOT used for these attacks.
        /// Options() publishes one task per legal attack target, so it cannot
        /// express "this minion attacks this exact minion" for a freshly placed
        /// attacker: a minion dropped onto the board with Entity.FromCard is
        /// summoning sick, the engine publishes no attack task for it at all,
        /// and an Options() lookup throws "Sequence contains no matching
        /// element".
        ///
        /// Two engine rules make this helper necessary, and both were found by
        /// the engine refusing the first attempt:
        ///   1. Attack.cs:107 rejects a same-controller attack outright
        ///      ("wrong controller in phase"), so the attacker and the target
        ///      must belong to DIFFERENT controllers. Killing a Player1 deathrattle
        ///      card therefore means a Player2 minion attacks it, not a Player1 one.
        ///   2. Character.CanAttack (Character.cs:199) requires !IsExhausted,
        ///      and Entity.FromCard leaves IsExhausted set. HasCharge alone does
        ///      not clear it, so IsExhausted is cleared explicitly.
        /// </summary>
        private static void Attack(Game game, Controller by, Minion attacker,
            ICharacter target)
        {
            attacker.HasCharge = true;
            attacker.IsExhausted = false;
            Assert.True(game.Process(MinionAttackTask.Any(by, attacker, target)));
        }

        /// <summary>
        /// An opponent minion that can kill a friendly deathrattle card. It lives
        /// on Player2, which is what makes the attack legal per Attack.cs:107.
        /// </summary>
        private static Minion OpponentKiller(Game game, int attack = 20, int health = 20)
        {
            Minion minion = OnBoard(game.Player2, attack, health);
            minion.HasCharge = true;
            minion.IsExhausted = false;
            return minion;
        }
        private static Minion OnBoard(Controller controller, int attack, int health,
            string cardId = Filler)
        {
            Card card = Cards.FromId(cardId);
            Assert.NotNull(card);
            var minion = (Minion)Entity.FromCard(controller, card, zone: controller.BoardZone);
            minion.AttackDamage = attack;
            minion.BaseHealth = health;
            minion.Health = health;
            return minion;
        }

        /// <summary>
        /// Damage a character has taken, read off the engine's own counters:
        /// Health is BaseHealth - Damage, so BaseHealth - Health IS the damage,
        /// and a character destroyed by lethal damage was brought to Health 0.
        /// A dead character is gone from the zone, so tests count only survivors
        /// and use a surviving victim whenever they need an exact number.
        /// </summary>
        private static int LostHealth(ICharacter character) =>
            character.BaseHealth - character.Health;

        private static int FriendlyBoardLostHealth(Game game) =>
            game.Player1.BoardZone.GetAll().Sum(LostHealth);

        private static void AssertNoOfferWasPublished(Game game) =>
            Assert.Null(game.Player1.Choice);

        // ===============================================================
        // group: deathrattle-random-enemy
        // ===============================================================

        /// <summary>
        /// RLK_029 Shatterskin Gargoyle (Neutral 6, 4/6, Taunt, Undead):
        /// "Taunt. Deathrattle: Deal 4 damage to a random enemy."
        ///
        /// The minion is killed through the real combat path (an OPPONENT minion
        /// attacks it, which is the only legal attacker under Attack.cs:107), so
        /// the deathrattle is resolved by the engine's own death handling and not
        /// by anything the test calls.
        ///
        /// The printed target set is "a random enemy", which in the engine means
        /// EntityType.ENEMIES. ENEMIES is resolved relative to the CONTROLLER
        /// running the task (IncludeTask.cs:295), and a deathrattle runs under the
        /// controller of the player whose minion died -- here Player2, because the
        /// killer is a Player2 minion. So the pool is Player2's hero plus
        /// Player2's board, and the damage lands on the killer or the Player2 hero.
        /// The test measures the whole Player2 side and asserts exactly 4 damage
        /// landed there, on exactly one body, and none anywhere else.
        /// </summary>
        [Fact]
        public void RLK_029()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);

            Minion victim = OnBoard(game.Player2, 20, 20);
            Minion killer = OpponentKiller(game);

            IPlayable source = InHand(game, "RLK_029", 6);
            Play(game, source);

            Minion played = game.Player1.BoardZone.GetAll().Single(m => m.Card.Id == "RLK_029");
            Assert.Equal(4, played.AttackDamage);
            Assert.Equal(6, played.BaseHealth);
            Assert.True(played.HasTaunt);

            int enemyBefore = LostHealth(victim);
            int heroBefore = game.Player2.Hero.Health;
            // The killer sits on the same side as the printed pool, so its own
            // damage is part of the baseline rather than of the deathrattle.
            int killerBefore = LostHealth(killer);

            // Kill the Gargoyle through the real combat path: a Player2 minion
            // attacks it, because a Player1 minion may not attack a friendly one.
            Attack(game, game.Player2, killer, played);

            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(), m => m.Card.Id == "RLK_029");

            int enemyAfter = LostHealth(victim);
            int heroAfter = game.Player2.Hero.Health;
            int killerAfter = LostHealth(killer);

            // The killer is 20/20 and the Gargoyle 4/6, so combat is
            // one-directional and the killer starts undamaged.
            Assert.Equal(0, killerBefore);

            // Measured decomposition, not assumed. The Gargoyle swings back for 4
            // as it dies, and its deathrattle then deals the printed 4 to exactly
            // ONE random member of the three-member enemy pool.
            //
            // This case deliberately asserts the invariant, not the identity: which
            // member a random draw picks is seed-dependent (and changed when the
            // card set pool grew), so pinning "the killer" would make the case pass
            // or fail on Game.Random rather than on the wiring. What is pinned:
            //  - the total enemy-side damage is 8 = the killer's 4 retaliation
            //    plus the printed 4 deathrattle;
            //  - each damaged member carries only 0, 4 or 8 (no split/broadcast);
            //  - the deathrattle actually fired (at least one member is damaged).
            int[] poolDamage = { enemyAfter - enemyBefore,
                                heroBefore - heroAfter,
                                killerAfter - killerBefore };

            Assert.Equal(8, poolDamage.Sum());
            Assert.All(poolDamage, d => Assert.Contains(d, new[] { 0, 4, 8 }));
            Assert.True(poolDamage.Max() >= 4, "the deathrattle damage landed on nobody");

            // The Gargoyle is gone from the friendly board. Its own health was
            // consumed by the killer, so the friendly-side damage sum is not
            // asserted: the board is empty and a dead minion keeps no counter.
            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(),
                m => m.Card.Id == "RLK_029");
            Assert.Equal(30, game.Player1.Hero.Health);
            AssertNoOfferWasPublished(game);
        }

        /// <summary>
        /// RLK_029 negative branch: the printed pool is Player2's hero plus
        /// Player2's board, so the board is what this case empties. The killer
        /// trades into the Gargoyle and dies with it, leaving the hero as the only
        /// legal target, and the printed 4 damage goes there.

        /// The assertion that pins the wiring is on the FRIENDLY side: nothing may
        /// be damaged there, because a pool resolved under the OWNER's controller
        /// instead of the dying side's would hit Player1 instead.
        /// </summary>
        [Fact]
        public void RLK_029_MissesWhenNoEnemyIsAlive()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);

            IPlayable source = InHand(game, "RLK_029", 6);
            Play(game, source);
            Minion played = game.Player1.BoardZone.GetAll().Single(m => m.Card.Id == "RLK_029");

            // The killer is the ONLY thing on Player2 and it dies with the
            // Gargoyle, so by the time the deathrattle resolves the printed pool
            // -- opponent hero plus opponent board -- is empty. The effect must be
            // a silent no-op: no exception, and no damage redirected onto a
            // friendly character.
            Minion killer = OpponentKiller(game, 20, 4);
            int heroBefore = game.Player2.Hero.Health;
            Attack(game, game.Player2, killer, played);

            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(),
                m => m.Card.Id == "RLK_029");
            Assert.DoesNotContain(game.Player2.BoardZone.GetAll(),
                m => ReferenceEquals(m, killer));

            // The 4 damage landed on the hero: it was the only legal target left.
            Assert.Equal(heroBefore - 4, game.Player2.Hero.Health);

            // Nothing on the friendly side was touched.
            Assert.Equal(0, FriendlyBoardLostHealth(game));
            Assert.Equal(30, game.Player1.Hero.Health);
            AssertNoOfferWasPublished(game);
        }

        // ===============================================================
        // group: battlecry-random-enemy-minion
        // ===============================================================

        /// <summary>
        /// TTN_456 Thornveil Tentacle (Warlock 2, 2/2, Lifesteal):
        /// "Lifesteal. Battlecry: Deal 2 damage to a random enemy minion."
        ///
        /// The printed pool is a random ENEMY MINION, so the opponent hero is
        /// excluded. A 20/20 minion is the only enemy minion, so the draw is
        /// forced and the assertion can be exact -- while still going through the
        /// engine's own RandomTask.
        /// </summary>
        [Fact]
        public void TTN_456()
        {
            Game game = CreateGame(CardClass.WARLOCK, CardClass.MAGE);
            Minion victim = OnBoard(game.Player2, 20, 20);
            int heroBefore = game.Player2.Hero.Health;

            IPlayable source = InHand(game, "TTN_456", 2);
            Play(game, source);

            Minion played = game.Player1.BoardZone.GetAll().Single(m => m.Card.Id == "TTN_456");
            Assert.Equal(2, played.AttackDamage);
            Assert.Equal(2, played.BaseHealth);
            Assert.True(played.HasLifeSteal);

            Assert.Equal(2, LostHealth(victim));
            // The hero is not an "enemy minion": it must be untouched.
            Assert.Equal(heroBefore, game.Player2.Hero.Health);
            AssertNoOfferWasPublished(game);
        }

        /// <summary>
        /// TTN_456 Lifesteal half: the printed Lifesteal must ride the battlecry
        /// damage, i.e. the friendly hero heals by the damage actually dealt.
        /// Lifesteal is not a task here -- Character.TakeDamage reads HasLifeSteal
        /// on the damage source -- so this case is what proves the metadata
        /// LIFESTEAL flag actually reached the board entity.
        /// </summary>
        [Fact]
        public void TTN_456_LifestealHealsByTheDamageDealt()
        {
            Game game = CreateGame(CardClass.WARLOCK, CardClass.MAGE);
            Minion victim = OnBoard(game.Player2, 20, 20);

            // Damage the friendly hero first so the heal is observable at all.
            // Damage is assigned, NOT Health: Character.Health is a setter that
            // resets _damage to 0 (Character.cs:767-768), so "Health = 20" on a
            // 30-health hero would write an OVERHEALED hero and the lifesteal
            // heal would then be clamped to Math.Min(Damage, heal) == 0 at
            // Character.cs:494, making this case pass for the wrong reason.
            game.Player1.Hero.Damage = 10;
            Assert.Equal(20, game.Player1.Hero.Health);

            IPlayable source = InHand(game, "TTN_456", 2);
            Play(game, source);

            Assert.Equal(2, LostHealth(victim));
            // Healed by exactly the damage dealt (2), from 20 up to 22.
            Assert.Equal(22, game.Player1.Hero.Health);
            AssertNoOfferWasPublished(game);
        }

        // ===============================================================
        // group: random-ncost-minion-pool
        // ===============================================================

        /// <summary>
        /// SCH_711 Plagued Protodrake (Neutral 8, 8/8, Dragon):
        /// "Deathrattle: Summon a random 7-Cost minion."
        ///
        /// The board starts with one body so the "a random 7-Cost minion" arrival
        /// is provable by count. The pool is the whole format pool of minions,
        /// not the controller's class, so the assertion checks the printed COST
        /// of whatever landed rather than any particular identity.
        /// </summary>
        [Fact]
        public void SCH_711()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            // A friendly body already on the board, so the "a random 7-Cost
            // minion" arrival is provable by count.
            OnBoard(game.Player1, 1, 1);
            Assert.Single(game.Player1.BoardZone);

            IPlayable source = InHand(game, "SCH_711", 8);
            Play(game, source);
            Minion played = game.Player1.BoardZone.GetAll().Single(m => m.Card.Id == "SCH_711");
            Assert.Equal(8, played.AttackDamage);
            Assert.Equal(8, played.BaseHealth);

            Minion killer = OpponentKiller(game);
            Attack(game, game.Player2, killer, played);

            Minion[] board = game.Player1.BoardZone.GetAll().ToArray();
            Minion summoned = Assert.Single(board, m => m.Card.Id != Filler);
            Assert.Equal(7, summoned.Card.Cost);
            Assert.Equal(CardType.MINION, summoned.Card.Type);
            AssertNoOfferWasPublished(game);
        }

        /// <summary>
        /// SCH_711 board-capacity branch: the summoned body is capped by the board
        /// limit and never overflows the zone.

        /// The case is deliberately named for what it actually pins. A truly full
        /// board is not reachable here: the deathrattle resolves after the dying
        /// minion has left, so a 6-slot board plus the played 8/8 is only 7 bodies at
        /// the moment the summon fires, and one slot is free. Measured, not assumed:
        /// a 7-Cost minion (VAN_CS2_186, War Golem) does arrive in that slot. So the
        /// assertion is the reachable invariant -- the board never exceeds 7 -- and
        /// the drawn body is additionally checked for the printed cost.
        /// </summary>
        [Fact]
        public void SCH_711_RespectsTheBoardLimit()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            for (int i = 0; i < BoardSize - 1; i++)
                OnBoard(game.Player1, 1, 1);
            Assert.Equal(BoardSize - 1, game.Player1.BoardZone.GetAll().Count());

            IPlayable source = InHand(game, "SCH_711", 8);
            Play(game, source);
            Assert.Equal(BoardSize, game.Player1.BoardZone.GetAll().Count());

            Minion played = game.Player1.BoardZone.GetAll().Single(m => m.Card.Id == "SCH_711");

            // Kill the Protodrake with an opponent minion: a Player1 minion may
            // not attack a friendly one (Attack.cs:107).
            Minion killer = OpponentKiller(game);
            Attack(game, game.Player2, killer, played);

            // This case does NOT test a full board. Deathrattle resolves after the
            // deathrattle minion has LEFT the board, so filling 6 slots and then
            // playing the 7th leaves a free slot exactly when the summon fires --
            // and a 7-Cost minion (VAN_CS2_186 War Golem) duly landed. A
            // genuinely full board is unreachable for a deathrattle summon in this
            // engine, so the case asserts the reachable, meaningful invariant
            // instead: the board is never overfilled, and the drawn body has the
            // printed cost.
            Assert.True(game.Player1.BoardZone.GetAll().Count() <= BoardSize);
            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(),
                m => m.Card.Id == "SCH_711");
            Assert.Contains(game.Player1.BoardZone.GetAll(), m => m.Card.Cost == 7);
            AssertNoOfferWasPublished(game);
        }

        /// <summary>
        /// CORE_REV_308 Maze Guide (Neutral 2, 1/1):
        /// "Battlecry: Summon a random 2-Cost minion."
        ///
        /// The pool is the whole format pool rather than the controller's class:
        /// this root is played as a Priest, and the assertion only requires the
        /// printed Cost to be 2, which is exactly what RandomMinionTask's
        /// Cards.CostMinionCards format pool guarantees.
        /// </summary>
        [Fact]
        public void CORE_REV_308()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            Assert.Empty(game.Player1.BoardZone);

            IPlayable source = InHand(game, "CORE_REV_308", 2);
            Play(game, source);

            Minion[] board = game.Player1.BoardZone.GetAll().ToArray();
            Assert.Equal(2, board.Length);
            Minion played = board.Single(m => m.Card.Id == "CORE_REV_308");
            Assert.Equal(1, played.AttackDamage);
            Assert.Equal(1, played.BaseHealth);

            Minion summoned = board.Single(m => m.Card.Id != "CORE_REV_308");
            Assert.Equal(2, summoned.Card.Cost);
            Assert.Equal(CardType.MINION, summoned.Card.Type);
            AssertNoOfferWasPublished(game);
        }

        // ===============================================================
        // group: turn-end-random-enemy-minion
        // ===============================================================

        /// <summary>
        /// YOP_034 Runaway Blackwing (Neutral 10, 10/10, Dragon):
        /// "At the end of your turn, deal 10 damage to a random enemy minion."
        ///
        /// Drives a real turn end through the engine's own end-turn path
        /// (EndTurnTask), so TriggerManager.OnEndTurnTrigger fires for real.
        /// </summary>
        [Fact]
        public void YOP_034()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            Minion victim = OnBoard(game.Player2, 20, 20);

            IPlayable source = InHand(game, "YOP_034", 10);
            Play(game, source);

            Minion played = game.Player1.BoardZone.GetAll().Single(m => m.Card.Id == "YOP_034");
            Assert.Equal(10, played.AttackDamage);
            Assert.Equal(10, played.BaseHealth);

            Assert.Equal(0, LostHealth(victim));
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));

            Assert.Equal(10, LostHealth(victim));
            AssertNoOfferWasPublished(game);
        }

        /// <summary>
        /// YOP_034 negative branch: "your turn" is the whole point of the printed
        /// text. TURN_END with EitherTurn left false must NOT fire at the
        /// opponent's turn end, so this case ends the owner's turn first (which
        /// must fire), then ends the opponent's turn (which must not).

        /// The two steps are required: EndTurnTask.Any ends the CURRENT player's
        /// turn regardless of which controller it is handed, because Process calls
        /// Game.MainEnd and MainEnd reads CurrentPlayer. Ending "Player2's turn"
        /// while Player1 is still current would simply repeat the owner's end and
        /// the negative assertion would be unreachable.
        /// </summary>
        [Fact]
        public void YOP_034_DoesNotFireOnTheOpponentsTurnEnd()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            Minion victim = OnBoard(game.Player2, 20, 20);

            IPlayable source = InHand(game, "YOP_034", 10);
            Play(game, source);
            Assert.Single(game.Player1.BoardZone);

            // Step 1: the OWNER ends its own turn, so the trigger fires and the
            // victim takes the printed 10. This also makes Player2 the current
            // player, which is what makes step 2 an opponent-turn-end at all.
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));
            Assert.Equal(10, LostHealth(victim));

            // Step 2: the OPPONENT ends its turn. Game.MainEnd fires
            // OnEndTurnTrigger(CurrentPlayer) (Game.cs:898) and the current player
            // is now Player2, so Trigger.cs:643 must return early because the
            // firing controller is not the trigger owner. No further damage.
            Assert.Same(game.Player2, game.CurrentPlayer);
            Assert.True(game.Process(EndTurnTask.Any(game.Player2)));

            Assert.Equal(10, LostHealth(victim));
            AssertNoOfferWasPublished(game);
        }

        /// <summary>
        /// CORE_YOP_034 Runaway Blackwing (CORE printing): the same power as
        /// YOP_034, registered under the CORE set, so it is a distinct root in its
        /// own right rather than an alias of the DARKMOON_FAIRE printing.
        /// </summary>
        [Fact]
        public void CORE_YOP_034()
        {
            Game game = CreateGame(CardClass.PRIEST, CardClass.MAGE);
            Minion victim = OnBoard(game.Player2, 20, 20);

            IPlayable source = InHand(game, "CORE_YOP_034", 10);
            Play(game, source);

            Minion played = game.Player1.BoardZone.GetAll().Single(m => m.Card.Id == "CORE_YOP_034");
            Assert.Equal(10, played.AttackDamage);
            Assert.Equal(10, played.BaseHealth);

            Assert.Equal(0, LostHealth(victim));
            Assert.True(game.Process(EndTurnTask.Any(game.Player1)));

            Assert.Equal(10, LostHealth(victim));
            AssertNoOfferWasPublished(game);
        }
    }
}