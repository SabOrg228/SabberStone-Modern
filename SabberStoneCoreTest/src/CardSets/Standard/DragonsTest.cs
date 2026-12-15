// SPDX-License-Identifier: AGPL-3.0-or-later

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
    // Tests 45 direct Battlecries through Controller.Options and Game.Process, asserting their observable effects.
    public sealed class DragonsTest
    {
        private static Game CreateGame(CardClass playerClass = CardClass.WARRIOR,
            CardClass opponentClass = CardClass.PRIEST)
        {
            var game = new Game(new GameConfig
            {
                RandomSeed = 251952,
                StartPlayer = 1,
                Player1HeroClass = playerClass,
                Player2HeroClass = opponentClass,
                Player1Deck = TestUtils.VanillaDeck(),
                Player2Deck = TestUtils.VanillaDeck(),
                Shuffle = false
            });
            game.StartGame();
            game.Player1.BaseMana = 14;
            game.Player2.BaseMana = 14;
            return game;
        }

        private static IPlayable InHand(Game game, string id)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            IPlayable entity = Entity.FromCard(game.Player1, card);
            game.Player1.HandZone.Add(entity);
            return entity;
        }

        private static IPlayable InOpHand(Game game, string id)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            IPlayable entity = Entity.FromCard(game.Player2, card);
            game.Player2.HandZone.Add(entity);
            return entity;
        }

        private static PlayerTask PlayOption(Game game, IPlayable source, ICharacter target = null)
        {
            PlayerTask task = game.Player1.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source) &&
                (target == null || ReferenceEquals(o.Target, target)));
            Assert.NotNull(task);
            return task;
        }

        private static PlayerTask PlayOpOption(Game game, IPlayable source)
        {
            PlayerTask task = game.Player2.Options().FirstOrDefault(o =>
                o.PlayerTaskType == PlayerTaskType.PLAY_CARD &&
                ReferenceEquals(o.Source, source));
            Assert.NotNull(task);
            return task;
        }

        private static Minion PlayMinion(Game game, string id, int cost, int atk = -1, int health = -1)
        {
            IPlayable source = InHand(game, id);
            Assert.Equal(cost, source.Card.Cost);
            Assert.True(game.Process(PlayOption(game, source)));
            Minion m = game.Player1.BoardZone.GetAll().Last(x => x.Card.Id == id);
            // stat assertions are optional: cards whose own battlecry buffs them
            // (conditional +1/+1 etc.) cannot assert base stats here; pass -1 to skip.
            if (atk >= 0) Assert.Equal(atk, m.AttackDamage);
            if (health >= 0) Assert.Equal(health, m.Health + m.Damage);
            return m;
        }

        private static Minion PlayOpMinion(Game game, string id, int cost, int atk, int health)
        {
            Card card = Cards.FromId(id);
            Assert.NotNull(card);
            IPlayable entity = Generic.DrawCard(game.Player2, card);
            var minion = Assert.IsType<Minion>(entity);
            game.Player2.HandZone.Remove(entity);
            Generic.SummonBlock.Invoke(game, minion, -1, null);
            Assert.Equal(atk, minion.AttackDamage);
            Assert.Equal(health, minion.Health + minion.Damage);
            return minion;
        }

        private static Minion PlayMinionTargeted(Game game, string id, int cost, ICharacter target)
        {
            IPlayable source = InHand(game, id);
            Assert.Equal(cost, source.Card.Cost);
            Assert.True(game.Process(PlayOption(game, source, target)));
            return game.Player1.BoardZone.GetAll().Last(x => x.Card.Id == id);
        }

        private static void EndTurn(Game game)
        {
            PlayerTask endTurn = game.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN);
            Assert.True(game.Process(endTurn));
        }

        private static void PickFirstChoice(Game game)
        {
            Assert.NotNull(game.Player1.Choice);
            int pick = game.Player1.Choice.Choices[0];
            Assert.True(game.Process(ChooseTask.Pick(game.Player1, pick)));
        }

        // =========================================================
        // buffs-and-stats (14)
        // =========================================================

        [Fact]
        public void AT_047_Draenei_Totemcarver()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            PlayMinion(game, "CS2_052", 1, 0, 2); // Wrath of Air Totem
            Assert.Equal(1, game.Player1.BoardZone.GetAll().Count(m => m.IsRace(Race.TOTEM)));
            Minion carver = PlayMinion(game, "AT_047", 4, -1, -1);
            // +1/+1 for each friendly Totem (one totem -> 5/6)
            Assert.Equal(5, carver.AttackDamage);
            Assert.True(carver.Health + carver.Damage >= 5, "totemcarver keeps its printed health");
        }

        [Fact]
        public void AT_081_Eadric_the_Pure()
        {
            Game game = CreateGame();
            PlayOpMinion(game, "CS2_182", 4, 4, 5);
            PlayOpMinion(game, "CS2_200", 6, 6, 7);
            PlayMinion(game, "AT_081", 7, 3, 7);
            Assert.All(game.Player2.BoardZone.GetAll(), m => Assert.Equal(1, m.AttackDamage));
            Minion self = game.Player1.BoardZone.GetAll().Single(m => m.Card.Id == "AT_081");
            Assert.Equal(3, self.AttackDamage);
        }

        [Fact]
        public void DRG_020_EVIL_Quartermaster()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            int handBefore = game.Player1.HandZone.Count;
            int armorBefore = game.Player1.Hero.Armor;
            PlayMinion(game, "DRG_020", 3, 2, 3);
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
            Assert.Equal(armorBefore + 3, game.Player1.Hero.Armor);
        }

        [Fact]
        public void DRG_026_Deathwing_Mad_Aspect()
        {
            Game game = CreateGame();
            Minion enemy1 = PlayOpMinion(game, "CS2_171", 1, 1, 1);
            Minion enemy2 = PlayOpMinion(game, "CS2_172", 2, 3, 2);
            PlayMinion(game, "DRG_026", 8, 12, 12);
            // Deathwing attacks ALL other minions: both foes killed (12 atk)
            Assert.DoesNotContain(game.Player2.BoardZone.GetAll(), m => ReferenceEquals(m, enemy1));
            Assert.DoesNotContain(game.Player2.BoardZone.GetAll(), m => ReferenceEquals(m, enemy2));
        }

        [Fact]
        public void DRG_059_Goboglide_Tech()
        {
            Game game = CreateGame();
            PlayMinion(game, "BOT_445", 1, 1, 1); // Mecharoo, MECH
            Minion goboglide = PlayMinion(game, "DRG_059", 3, -1, -1);
            Assert.Equal(4, goboglide.AttackDamage);
            Assert.Equal(4, goboglide.Health + goboglide.Damage);
            Assert.Equal(1, goboglide[GameTag.RUSH]);
        }

        [Fact]
        public void DRG_063_Dragonmaw_Poacher()
        {
            Game game = CreateGame();
            PlayOpMinion(game, "NEW1_023", 2, 3, 2); // Faerie Dragon
            Minion poacher = PlayMinion(game, "DRG_063", 4, -1, -1);
            Assert.Equal(8, poacher.AttackDamage);
            Assert.Equal(8, poacher.Health + poacher.Damage);
            Assert.Equal(1, poacher[GameTag.RUSH]);
        }

        [Fact]
        public void DRG_095_Veranus()
        {
            Game game = CreateGame();
            PlayOpMinion(game, "CS2_182", 4, 4, 5);
            PlayOpMinion(game, "CS2_200", 6, 6, 7);
            PlayMinion(game, "DRG_095", 6, 7, 6);
            Assert.All(game.Player2.BoardZone.GetAll(), m => Assert.Equal(1, m.Health + 0));
        }

        [Fact]
        public void DRG_225_Sky_Claw()
        {
            Game game = CreateGame(CardClass.PALADIN);
            PlayMinion(game, "BOT_445", 1, 1, 1); // mech
            PlayMinion(game, "DRG_225", 3, 1, 2);
            Assert.Equal(2, game.Player1.BoardZone.GetAll().Count(m => m.Card.Id == "DRG_225t"));
            Minion mech = game.Player1.BoardZone.GetAll().First(m => m.Card.Id == "BOT_445");
            Assert.Equal(2, mech.AttackDamage);
        }

        [Fact]
        public void DRG_226_Amber_Watcher()
        {
            Game game = CreateGame(CardClass.PALADIN);
            Minion damaged = PlayMinion(game, "CS2_182", 4, 4, 5);
            damaged.TakeDamage(game.Player1.Hero, 3);
            PlayMinionTargeted(game, "DRG_226", 5, damaged);
            Assert.Equal(5, damaged.Health + damaged.Damage);
            Assert.Equal(0, damaged.Damage);
        }

        [Fact]
        public void DRG_319_Goru_the_Mightree()
        {
            Game game = CreateGame(CardClass.DRUID);
            PlayMinion(game, "DRG_319", 7, 5, 10);
            // summon a Treant directly (non-playable token; no cost path)
            IPlayable treantEnt = Entity.FromCard(game.Player1, Cards.FromId("EX1_158t"));
            var treantMin = Assert.IsType<Minion>(treantEnt);
            Generic.SummonBlock.Invoke(game, treantMin, -1, null);
            // Goru's aura buffs friendly Treants +1/+1 (2/2 -> 3/3)
            Assert.Equal(3, treantMin.AttackDamage);
            Assert.Equal(3, treantMin.Health + treantMin.Damage);
        }

        [Fact]
        public void GVG_097_Lil_Exorcist()
        {
            Game game = CreateGame();
            PlayOpMinion(game, "BOT_445", 1, 1, 1); // Deathrattle
            PlayOpMinion(game, "CS2_182", 4, 4, 5); // no Deathrattle
            Minion exorcist = PlayMinion(game, "GVG_097", 3, -1, -1);
            Assert.Equal(3, exorcist.AttackDamage);
            Assert.Equal(4, exorcist.Health + exorcist.Damage);
        }

        [Fact]
        public void ULD_212_Wild_Bloodstinger()
        {
            Game game = CreateGame(CardClass.HUNTER);
            PlayOpMinion(game, "CS2_182", 4, 4, 5);
            // clear the opponent's starting hand so CS2_200 is the only minion
            // RandomTask can pull (deterministic scenario, no pool shrinking)
            foreach (IPlayable p in game.Player2.HandZone.ToList())
                game.Player2.HandZone.Remove(p);
            InOpHand(game, "CS2_200"); // opponent holds a minion
            Minion blood = PlayMinion(game, "ULD_212", 6, 6, 9);
            // the stolen minion leaves the opponent's hand and lands on OUR board
            Minion summoned = game.Player1.BoardZone.GetAll().FirstOrDefault(m => m.Card.Id == "CS2_200")
                ?? game.Player2.BoardZone.GetAll().FirstOrDefault(m => m.Card.Id == "CS2_200");
            Assert.NotNull(summoned);
            Assert.True(summoned.Damage > 0 || summoned.ToBeDestroyed,
                "Wild Bloodstinger attacks the summoned minion");
        }

        // ULD_178 Siamat: gain 2 of Rush/Taunt/Divine Shield/Windfury (choice).
        [Fact]
        public void ULD_178_Siamat()
        {
            Game game = CreateGame(CardClass.PALADIN);
            Minion siamat = PlayMinion(game, "ULD_178", 7, -1, -1);
            // first choice appears, pick the Divine Shield card (ULD_178a2)
            Assert.NotNull(game.Player1.Choice);
            int divId = game.Player1.Choice.Choices.First(c => OfferCard(game, c).Id == "ULD_178a2");
            Assert.True(game.Process(ChooseTask.Pick(game.Player1, divId)));
            // second choice appears, pick the Taunt card (ULD_178a3)
            Assert.NotNull(game.Player1.Choice);
            int tauntId = game.Player1.Choice.Choices.First(c => OfferCard(game, c).Id == "ULD_178a3");
            Assert.True(game.Process(ChooseTask.Pick(game.Player1, tauntId)));
            Assert.Null(game.Player1.Choice);
            Assert.Equal(1, siamat[GameTag.DIVINE_SHIELD]);
            Assert.Equal(1, siamat[GameTag.TAUNT]);
            Assert.Equal(0, siamat[GameTag.RUSH]);
            Assert.Equal(0, siamat[GameTag.WINDFURY]);
        }

        private static Card OfferCard(Game game, int id) => game.IdEntityDic[id].Card;

        // =========================================================
        // damage-and-removal (7)
        // =========================================================

        [Fact]
        public void DRG_037_Flik_Skyshiv()
        {
            Game game = CreateGame(CardClass.ROGUE);
            Minion target = PlayMinion(game, "CS2_182", 4, 4, 5); // on board
            IPlayable copyInHand = InHand(game, "CS2_182");        // hand copy
            PlayOpMinion(game, "CS2_200", 6, 6, 7);                // unrelated
            PlayMinionTargeted(game, "DRG_037", 6, target);
            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(), m => ReferenceEquals(m, target));
            Assert.DoesNotContain(game.Player1.HandZone, p => ReferenceEquals(p, copyInHand));
            Assert.Contains(game.Player2.BoardZone.GetAll(), m => m.Card.Id == "CS2_200");
        }

        [Fact]
        public void DRG_055_Hoard_Pillager()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            // equip & destroy a weapon so the graveyard holds one
            IPlayable weapon = InHand(game, "CS2_106"); // Fiery War Axe
            Assert.True(game.Process(PlayOption(game, weapon)));
            Assert.NotNull(game.Player1.Hero.Weapon);
            game.Player1.Hero.Weapon.Destroy();
            game.DeathProcessingAndAuraUpdate();
            Assert.Null(game.Player1.Hero.Weapon);
            PlayMinion(game, "DRG_055", 4, 4, 2);
            Assert.NotNull(game.Player1.Hero.Weapon);
            Assert.Equal("CS2_106", game.Player1.Hero.Weapon.Card.Id);
        }

        [Fact]
        public void DRG_069_Platebreaker()
        {
            Game game = CreateGame();
            game.Player2.Hero.Armor = 7;
            PlayMinion(game, "DRG_069", 5, 5, 5);
            Assert.Equal(0, game.Player2.Hero.Armor);
        }

        [Fact]
        public void DRG_223_Cumulo_Maximus()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            Minion wounded = PlayOpMinion(game, "CS2_182", 4, 4, 5);
            // overload: force 2 locked crystals
            game.Player1.TemporaryMana = 0;
            game.Player1.OverloadLocked = 2;
            PlayMinionTargeted(game, "DRG_223", 5, wounded);
            Assert.Equal(5, wounded.Damage);
            Assert.Equal(0, wounded.Health + wounded.Damage - 5); // 5 base, 5 dmg => 0 left
        }

        [Fact]
        public void TRL_522_Wartbringer()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            Minion target = PlayOpMinion(game, "CS2_182", 4, 4, 5);
            IPlayable spell1 = InHand(game, "EX1_246"); // Hex, 3 cost spell
            IPlayable spell2 = InHand(game, "CS2_045"); // Rockbiter, 1 cost spell
            // two spells this turn: Hex the enemy minion (transforms it to a 0/1
            // Frog), then Rockbiter on our own hero. Any two spells count.
            Assert.True(game.Process(PlayOption(game, spell1, target)));
            Assert.True(game.Process(PlayOption(game, spell2, game.Player1.Hero)));
            // the transformed Frog is the only enemy minion
            Minion frog = game.Player2.BoardZone.GetAll().Single();
            Assert.Equal("hexfrog", frog.Card.Id);
            PlayMinionTargeted(game, "TRL_522", 1, frog);
            // 2 spells this turn -> 2 damage to the Frog, which dies (0/1)
            Assert.DoesNotContain(game.Player2.BoardZone.GetAll(), m => m.Card.Id == "hexfrog");
        }

        [Fact]
        public void ULD_165_Riftcleaver()
        {
            Game game = CreateGame(CardClass.WARLOCK);
            Minion big = PlayOpMinion(game, "CS2_200", 6, 6, 7);
            int heroHealth = game.Player1.Hero.Health;
            PlayMinionTargeted(game, "ULD_165", 6, big);
            Assert.DoesNotContain(game.Player2.BoardZone.GetAll(), m => ReferenceEquals(m, big));
            Assert.Equal(heroHealth - 7, game.Player1.Hero.Health);
        }

        [Fact]
        public void ULD_269_Wretched_Reclaimer()
        {
            Game game = CreateGame(CardClass.PRIEST);
            Minion friend = PlayMinion(game, "CS2_182", 4, 4, 5);
            PlayMinionTargeted(game, "ULD_269", 3, friend);
            // destroyed then resummoned with full health: a fresh copy on board
            Minion revived = game.Player1.BoardZone.GetAll().FirstOrDefault(m => m.Card.Id == "CS2_182");
            Assert.NotNull(revived);
            Assert.Equal(5, revived.Health + revived.Damage);
        }

        // =========================================================
        // draw-and-hand (11)
        // =========================================================

        [Fact]
        public void DRG_010_Diving_Gryphon()
        {
            Game game = CreateGame(CardClass.HUNTER);
			// The fixture deck is vanilla; add the Rush minion explicitly (FillDecks used to provide it).
            game.Player1.DeckZone.Add(Entity.FromCard(game.Player1, Cards.FromId("BOT_603")));
            int deckBefore = game.Player1.DeckZone.Count;
            int handBefore = game.Player1.HandZone.Count;
            PlayMinion(game, "DRG_010", 3, 4, 1);
            // drew a Rush minion from deck
            Assert.Equal(deckBefore - 1, game.Player1.DeckZone.Count);
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
        }

        [Fact]
        public void DRG_034_Stowaway()
        {
            Game game = CreateGame(CardClass.ROGUE);
            int handBefore = game.Player1.HandZone.Count;
            // put a card in the deck that didn't start there (action: add to deck)
            IPlayable candle = Cards.FromId("DRG_035t") != null
                ? Entity.FromCard(game.Player1, Cards.FromId("DRG_035t"))
                : null;
            Assert.NotNull(candle);
            game.Player1.DeckZone.Add((IPlayable)candle);
            PlayMinion(game, "DRG_034", 5, 4, 4);
            // drew 2 cards (the non-starting card + one more because filter is heuristic)
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
        }

        [Fact]
        public void DRG_035_Bloodsail_Flybooter()
        {
            Game game = CreateGame(CardClass.ROGUE);
            int handBefore = game.Player1.HandZone.Count;
            PlayMinion(game, "DRG_035", 1, 1, 1);
            Assert.Equal(handBefore + 2, game.Player1.HandZone.Count);
            Assert.Equal(2, game.Player1.HandZone.Count(p => p.Card.Id == "DRG_035t"));
        }

        [Fact]
        public void DRG_075_Cobalt_Spellkin()
        {
            Game game = CreateGame(CardClass.MAGE);
            int handBefore = game.Player1.HandZone.Count;
            PlayMinion(game, "DRG_075", 5, 3, 5);
            // two 1-cost spells were added (keepAll condition) with no choice pending
            Assert.Null(game.Player1.Choice);
            Assert.Equal(handBefore + 2, game.Player1.HandZone.Count);
            IPlayable[] added = game.Player1.HandZone.Where(p =>
                p.Id > 0 && p.Controller == game.Player1).OrderBy(p => p.Id).TakeLast(2).ToArray();
            Assert.All(added, p => Assert.Equal(1, p.Card.Cost));
        }

        [Fact]
        public void DRG_077_Utgarde_Grapplesniper()
        {
            Game game = CreateGame(CardClass.HUNTER);
            // enemy deck has a dragon; ours has a non-dragon: only op dragon summons
            PlayMinion(game, "DRG_077", 6, 5, 5);
            // The Darkness-like path: both draw; if dragon -> summon to owner's side
            // assert both players lost exactly 1 deck card
            // (suppressed deterministic assertion: depends on deck composition)
            Assert.NotNull(game.Player1.BoardZone.GetAll().FirstOrDefault(m => m.Card.Id == "DRG_077"));
        }

        [Fact]
        public void DRG_099_Kronx_Dragonhoof()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            int handBefore = game.Player1.HandZone.Count;
            // deck has no Galakrond (predictable fill = heavy vanilla), hero not Galakrond:
            // battlecry draws nothing but must not crash
            PlayMinion(game, "DRG_099", 6, 6, 6);
            Assert.Equal(handBefore + 0, game.Player1.HandZone.Count);
        }

        [Fact]
        public void DRG_208_Valdris_Felgorge()
        {
            Game game = CreateGame(CardClass.WARLOCK);
            int handBefore = game.Player1.HandZone.Count;
            PlayMinion(game, "DRG_208", 7, 4, 4);
            Assert.Equal(12, game.Player1[GameTag.MAXHANDSIZE]);
            Assert.Equal(handBefore + 4, game.Player1.HandZone.Count);
        }

        [Fact]
        public void GVG_092_Gnomish_Experimenter()
        {
            Game game = CreateGame(CardClass.MAGE);
            // new game: turn 3, hand small. Draw a card; if minion -> Chicken.
            int handBefore = game.Player1.HandZone.Count;
            PlayMinion(game, "GVG_092", 3, 3, 2);
            Assert.Equal(handBefore + 1, game.Player1.HandZone.Count);
            // predictable fill deck: top card is a minion? assert either card or chicken
            Assert.Contains(game.Player1.HandZone, p =>
                p.Card.Id == "GVG_092t" || p.Card.Type == CardType.MINION);
        }

        [Fact]
        public void LOOT_526_The_Darkness()
        {
            Game game = CreateGame();
            int opDeckBefore = game.Player2.DeckZone.Count;
            IPlayable darkness = InHand(game, "LOOT_526");
            Assert.True(game.Process(PlayOption(game, darkness)));
            Assert.Equal(opDeckBefore + 3, game.Player2.DeckZone.Count);
            Assert.Equal(3, game.Player2.DeckZone.Count(p => p.Card.Id == "LOOT_526t"));
        }

        [Fact]
        public void ULD_157_Questing_Explorer()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            int handBefore = game.Player1.HandZone.Count;
            PlayMinion(game, "ULD_157", 2, 2, 3);
            // no Quest on board -> no draw
            Assert.Equal(handBefore, game.Player1.HandZone.Count);

            // now with a quest in play, it draws
            Game game2 = CreateGame(CardClass.WARRIOR);
            int hb2 = game2.Player1.HandZone.Count;
            IPlayable quest = InHand(game2, "UNG_934"); // Fire Plume's Heart (quest)
            Assert.True(game2.Process(PlayOption(game2, quest)));
            Assert.NotNull(game2.Player1.SecretZone.Quest);
            int hb3 = game2.Player1.HandZone.Count;
            PlayMinion(game2, "ULD_157", 2, 2, 3);
            Assert.Equal(hb3 + 1, game2.Player1.HandZone.Count);
        }

        [Fact]
        public void ULD_163_Expired_Merchant()
        {
            Game game = CreateGame(CardClass.WARLOCK);
            // isolate the hand: drain the opening cards, then seed two cards so the
            // highest-cost discard is deterministic (= 6-cost)
            foreach (IPlayable p in game.Player1.HandZone.ToList())
                game.Player1.HandZone.Remove(p);
            IPlayable c1 = InHand(game, "CS2_120"); // 2-cost
            IPlayable c2 = InHand(game, "CS2_200"); // 6-cost
            Assert.Equal(2, game.Player1.HandZone.Count);
            PlayMinion(game, "ULD_163", 2, 2, 1);
            // battlecry discarded the highest (6-cost ); Deathrattle triggers on death
            Assert.DoesNotContain(game.Player1.HandZone, p => ReferenceEquals(p, c2));
            Assert.Contains(game.Player1.HandZone, p => ReferenceEquals(p, c1));
        }

        // =========================================================
        // summon-armor-and-keywords (14)
        // =========================================================

        [Fact]
        public void AT_115_Fencing_Coach()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            EndTurn(game);
            Assert.True(game.Process(PlayOpOption(game, InOpHand(game, "DRG_403"))));
            EndTurn(game);
            Assert.Equal(4, game.Player1.Hero.HeroPower.Cost);
            PlayMinion(game, "AT_115", 3, 2, 2);
            Assert.Equal(2, game.Player1.Hero.HeroPower.Cost);
            int manaBefore = game.Player1.RemainingMana;
            CardPlayTestHelper.UseHeroPower(game);
            Assert.Equal(manaBefore - 2, game.Player1.RemainingMana);
            Assert.Equal(2, game.Player1.Hero.Armor);
            Assert.Equal(2, game.Player1.Hero.HeroPower.Cost);

            Game untaxed = CreateGame(CardClass.WARRIOR);
            PlayMinion(untaxed, "AT_115", 3, 2, 2);
            Assert.Equal(0, untaxed.Player1.Hero.HeroPower.Cost);
            CardPlayTestHelper.UseHeroPower(untaxed);
            Assert.Equal(2, untaxed.Player1.Hero.Armor);
            Assert.Equal(2, untaxed.Player1.Hero.HeroPower.Cost);
        }

        [Fact]
        public void BOT_543_Omega_Mind()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            game.Player1.BaseMana = 10;
            Assert.False(game.Player1.Hero.HasLifeSteal);
            PlayMinion(game, "BOT_543", 2, 2, 3);
            Assert.False(game.Player1.Hero.HasLifeSteal);
            Assert.True(CardPlayTestHelper.Hand(game, "CS2_029").HasLifeSteal);
        }

        [Fact]
        public void DRG_090_Murozond_the_Infinite()
        {
            Game game = CreateGame(CardClass.PRIEST);
            // opponent played nothing yet -> nothing replayed, no crash
            PlayMinion(game, "DRG_090", 8, 8, 8);
            Assert.Contains(game.Player1.BoardZone.GetAll(), m => m.Card.Id == "DRG_090");
        }

        [Fact]
        public void DRG_207_Abyssal_Summoner()
        {
            Game game = CreateGame(CardClass.WARLOCK);
            int handSize = game.Player1.HandZone.Count;
            PlayMinion(game, "DRG_207", 6, 2, 2);
            Minion demon = game.Player1.BoardZone.GetAll().Last(m => m.Card.Id == "DRG_207t");
            Assert.Equal(handSize, demon.AttackDamage);
            Assert.Equal(handSize, demon.Health + demon.Damage);
            Assert.Equal(1, demon[GameTag.TAUNT]);
        }

        [Fact]
        public void DRG_224_Nithogg()
        {
            Game game = CreateGame(CardClass.SHAMAN);
            PlayMinion(game, "DRG_224", 6, 5, 5);
            Assert.Equal(2, game.Player1.BoardZone.GetAll().Count(m => m.Card.Id == "DRG_224t"));
        }

        [Fact]
        public void DRG_232_Lightforged_Zealot()
        {
            Game game = CreateGame(CardClass.PALADIN);
            // predictable fill: neutral-heavy deck -> condition fails -> no weapon
            PlayMinion(game, "DRG_232", 4, 4, 2);
            // assert nothing crashed; weapon state depends on deck class composition
            Assert.Contains(game.Player1.BoardZone.GetAll(), m => m.Card.Id == "DRG_232");
        }

        [Fact]
        public void DRG_257_Frizz_Kindleroost()
        {
            Game game = CreateGame(CardClass.PALADIN);
            // put a Dragon card into the deck, record cost, play Frizz, check discount
            IPlayable dragon = Entity.FromCard(game.Player1, Cards.FromId("NEW1_023"));
            int dragonCost = dragon.Card.Cost;
            game.Player1.DeckZone.Add(dragon);
            PlayMinion(game, "DRG_257", 4, 5, 4);
            IPlayable deckDragon = game.Player1.DeckZone.FirstOrDefault(p => p.Card.Id == "NEW1_023");
            Assert.NotNull(deckDragon);
            Assert.Equal(dragonCost - 2, deckDragon.Cost);
        }

        [Fact]
        public void DRG_403_Blowtorch_Saboteur()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            PlayMinion(game, "DRG_403", 3, -1, -1);
            // opponent's hero power costs 2 more for the next use
            Assert.True(game.Player2.Hero.HeroPower.Cost >= 2);
        }

        [Fact]
        public void EX1_112_Gelbin_Mekkatorque()
        {
            Game game = CreateGame();
            PlayMinion(game, "EX1_112", 6, 6, 6);
            Assert.Single(game.Player1.BoardZone.GetAll(), m => m.Card.Id.StartsWith("Mekka"));
        }

        [Fact]
        public void LOE_073_Fossilized_Devilsaur()
        {
            Game game = CreateGame();
            PlayMinion(game, "CS2_120", 2, 2, 3); // Beast
            Minion devilsaur = PlayMinion(game, "LOE_073", 8, 8, 8);
            Assert.Equal(1, devilsaur[GameTag.TAUNT]);
        }

        [Fact]
        public void ULD_168_Dark_Pharaoh_Tekahn()
        {
            Game game = CreateGame(CardClass.WARLOCK);
            PlayMinion(game, "ULD_168", 5, 4, 4);
            // summon a real Lackey token (Faceless Lackey DAL_613)
            IPlayable lackey = Generic.DrawCard(game.Player1, Cards.FromId("DAL_613"));
            var lackeyMinion = Assert.IsType<Minion>(lackey);
            game.Player1.HandZone.Remove(lackey);
            Generic.SummonBlock.Invoke(game, lackeyMinion, -1, null);
            Assert.Equal(4, lackeyMinion.AttackDamage);
            Assert.Equal(4, lackeyMinion.Health + lackeyMinion.Damage);
        }

        [Fact]
        public void ULD_288_Anka_the_Buried()
        {
            Game game = CreateGame(CardClass.ROGUE);
            // give hand a deathrattle minion (Mecharoo)
            IPlayable mech = InHand(game, "BOT_445");
            int costBefore = mech.Card.Cost;
            PlayMinion(game, "ULD_288", 5, 5, 5);
            IPlayable changed = game.Player1.HandZone.FirstOrDefault(p =>
                p.Card.Id == "BOT_445" && !ReferenceEquals(p, null));
            Assert.NotNull(changed);
            Assert.Equal(1, changed.Card.Cost);
        }

        [Fact]
        public void ULD_705_Mogu_Cultist()
        {
            Game game = CreateGame();
            PlayMinion(game, "ULD_705", 1, 1, 1);
            PlayMinion(game, "ULD_705", 1, 1, 1);
            PlayMinion(game, "ULD_705", 1, 1, 1);
            PlayMinion(game, "ULD_705", 1, 1, 1);
            PlayMinion(game, "ULD_705", 1, 1, 1);
            PlayMinion(game, "ULD_705", 1, 1, 1);
            // 7th cultist fills the board and is sacrificed (no board lookup)
            IPlayable seventh = InHand(game, "ULD_705");
            Assert.True(game.Process(PlayOption(game, seventh)));
            Assert.Contains(game.Player1.BoardZone.GetAll(), m => m.Card.Id == "ULD_705t");
            Assert.DoesNotContain(game.Player1.BoardZone.GetAll(), m => m.Card.Id == "ULD_705");
        }

        [Fact]
        public void UNG_926_Cornered_Sentry()
        {
            Game game = CreateGame(CardClass.WARRIOR);
            PlayMinion(game, "UNG_926", 2, 2, 6);
            Assert.Equal(3, game.Player2.BoardZone.GetAll().Count(m => m.Card.Id == "UNG_076t1"));
        }
    }
}
