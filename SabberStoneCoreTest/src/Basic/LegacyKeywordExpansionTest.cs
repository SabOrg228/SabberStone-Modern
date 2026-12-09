// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using Xunit;

namespace SabberStoneCoreTest.Basic
{
    public sealed class LegacyKeywordExpansionTest
    {
        [Theory]
        [InlineData(1, false)]
        [InlineData(2, true)]
        public void Twinspell_RisingWinds_ResolvesEachChoiceAndLeavesOneCopy(int choice, bool summonsEagle)
        {
            Game game = MultiKeywordMechanicsTest.Create();
            IPlayable spell = MultiKeywordMechanicsTest.Hand(game, "YOD_001");

            Play(game, spell, chooseOne: choice);

            IPlayable copy = Assert.Single(game.CurrentPlayer.HandZone, p => p.Card.Id == "YOD_001ts");
            Assert.False(copy.Card.TwinSpell);
            Assert.Equal(summonsEagle, game.CurrentPlayer.BoardZone.Any(m => m.Card.Id == "YOD_001t"));
            Assert.Equal(choice == 1, game.CurrentPlayer.HandZone.Any(p => p.Id != copy.Id));
        }

        [Fact]
        public void Twinspell_FreshScent_BuffsOnlyBeastAndCreatesNonTwinCopy()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion beast = AddMinion(game.CurrentPlayer, "CS2_171");
            Minion other = AddMinion(game.CurrentPlayer, "CS2_182");
            IPlayable spell = MultiKeywordMechanicsTest.Hand(game, "YOD_005");
            int attack = beast.AttackDamage;
            int health = beast.Health;
            int otherAttack = other.AttackDamage;

            Play(game, spell, beast);

            Assert.Equal(attack + 2, beast.AttackDamage);
            Assert.Equal(health + 2, beast.Health);
            Assert.Equal(otherAttack, other.AttackDamage);
            IPlayable copy = Assert.Single(game.CurrentPlayer.HandZone, p => p.Card.Id == "YOD_005ts");
            Assert.False(copy.Card.TwinSpell);
        }

        [Fact]
        public void Twinspell_AirRaid_SummonsTwoTauntRecruitsAndCreatesCopy()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            IPlayable spell = MultiKeywordMechanicsTest.Hand(game, "YOD_012");

            Play(game, spell);

            Assert.Equal(2, game.CurrentPlayer.BoardZone.Count);
            Assert.All(game.CurrentPlayer.BoardZone, minion =>
            {
                Assert.True(minion.HasTaunt);
                Assert.Equal(1, minion.AttackDamage);
                Assert.Equal(1, minion.Health);
            });
            IPlayable copy = Assert.Single(game.CurrentPlayer.HandZone, p => p.Card.Id == "YOD_012ts");
            Assert.False(copy.Card.TwinSpell);
        }

        [Fact]
        public void Echo_Lightspeed_BuffsTargetAndCanBeRepeatedWhileEchoCopyRemains()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion target = AddMinion(game.CurrentPlayer, "CS2_182");
            IPlayable spell = MultiKeywordMechanicsTest.Hand(game, "GDB_457");
            int attack = target.AttackDamage;
            int health = target.Health;

            Play(game, spell, target);

            Assert.Equal(attack + 1, target.AttackDamage);
            Assert.Equal(health + 2, target.Health);
            Assert.True(target.IsRush);
            IPlayable copy = Assert.Single(game.CurrentPlayer.HandZone, p => p.Card.Id == "GDB_457");
            game.CurrentPlayer.UsedMana = 0;
            Play(game, copy, target);
            Assert.Single(game.CurrentPlayer.HandZone, p => p.Card.Id == "GDB_457");
            Assert.Equal(attack + 2, target.AttackDamage);
            Assert.Equal(health + 4, target.Health);
        }

        [Fact]
        public void Echo_TimeLostRaptor_CreatesEchoedMinionAfterLegalPlay()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            IPlayable raptor = MultiKeywordMechanicsTest.Hand(game, "WON_027");

            Play(game, raptor);

            Assert.Contains(game.CurrentPlayer.BoardZone, minion => minion.Id == raptor.Id);
            Assert.Single(game.CurrentPlayer.HandZone, card => card.Card.Id == "WON_027");
        }

        [Fact]
        public void Echo_GhostlyCopyInHand_HandReplacementDoesNotBreakEndOfTurnCleanup()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion target = AddMinion(game.CurrentPlayer, "CS2_182");
            IPlayable spell = MultiKeywordMechanicsTest.Hand(game, "GDB_457");

            Play(game, spell, target);
            IPlayable ghostly = Assert.Single(game.CurrentPlayer.HandZone, p => p.Card.Id == "GDB_457");
            Assert.Equal(1, ghostly[GameTag.GHOSTLY]);

            // Golden Kobold replaces the hand: the Ghostly copy leaves it, so its Zone is cleared
            // while its id stays in Game.GhostlyCards. End of turn must skip that stale entry.
            IPlayable kobold = MultiKeywordMechanicsTest.Hand(game, "VAC_702t4");
            game.CurrentPlayer.UsedMana = 0;
            Play(game, kobold);

            Assert.DoesNotContain(ghostly, game.CurrentPlayer.HandZone);
            EndCurrentTurn(game);
            Assert.DoesNotContain(ghostly, game.CurrentPlayer.HandZone);
        }

        [Theory]
        [InlineData("DEEP_015", false)]
        [InlineData("TTN_077", true)]
        [InlineData("TTN_087", false)]
        [InlineData("TTN_471", true)]
        [InlineData("TTN_852", true)]
        [InlineData("TTN_921", true)]
        [InlineData("TTN_923", false)]
        public void Magnetic_MergesIntoMechanicalMinionAndTransfersCardBehavior(string id, bool hasAttackTrigger)
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion host = AddMinion(game.CurrentPlayer, "EX1_556");
            IPlayable modular = MultiKeywordMechanicsTest.Hand(game, id);
            int attack = host.AttackDamage;
            int health = host.Health;
            int addedAttack = modular.Card.ATK;
            int addedHealth = modular.Card.Health;
            var action = LegalPlay(game, modular, zonePosition: host.ZonePosition);

            Assert.True(game.Process(action));

            Assert.Single(game.CurrentPlayer.BoardZone);
            Assert.Equal(attack + addedAttack, host.AttackDamage);
            Assert.Equal(health + addedHealth, host.Health);
            if (id == "TTN_923")
                Assert.Equal(TriggerType.TURN_START, host.ActivatedTrigger?.Type);
            else
                Assert.Equal(hasAttackTrigger, host.ActivatedTrigger != null);
            Assert.DoesNotContain(modular, game.CurrentPlayer.BoardZone);
            if (id == "DEEP_015") Assert.True(host[GameTag.REBORN] > 0);
            if (id == "TTN_087") Assert.True(host.IsRush);
            if (id == "TTN_923") Assert.True(host.HasStealth);
        }

        [Fact]
        public void Magnetic_TTN077DoesNotTransferAdjacentAuraContributionFromPlayedMinion()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion direWolf = AddMinion(game.CurrentPlayer, "EX1_162");
            Minion host = AddMinion(game.CurrentPlayer, "EX1_556");
            Assert.Equal(host.Card.ATK + 1, host.AttackDamage);

            IPlayable magnetic = MultiKeywordMechanicsTest.Hand(game, "TTN_077");
            game.CurrentPlayer.UsedMana = 0;
            Assert.True(game.Process(LegalPlay(game, magnetic, zonePosition: host.ZonePosition)));

            Assert.Equal(2, game.CurrentPlayer.BoardZone.Count);
            Assert.Equal(host.Card.ATK + magnetic.Card.ATK + 1, host.AttackDamage);
            Assert.Contains(direWolf, game.CurrentPlayer.BoardZone);
        }

        [Fact]
        public void Magnetic_TTN077PreservesNativeHandBuffWhileRemovingAdjacentAuraBonus()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion minibot = MultiKeywordMechanicsTest.PlayMinion(game, "TTN_852");
            Minion direWolf = AddMinion(game.CurrentPlayer, "EX1_162");
            Minion host = AddMinion(game.CurrentPlayer, "EX1_556");
            Minion magnetic = Assert.IsType<Minion>(MultiKeywordMechanicsTest.Hand(game, "TTN_077"));

            AttackWith(game, minibot, game.CurrentOpponent.Hero);

            Assert.Equal(magnetic.Card.ATK + 1, magnetic.AttackDamage);
            Assert.Equal(magnetic.Card.Health + 1, magnetic.Health);

            game.CurrentPlayer.UsedMana = 0;
            Assert.True(game.Process(LegalPlay(game, magnetic, zonePosition: host.ZonePosition)));

            Assert.Equal(host.Card.ATK + magnetic.Card.ATK + 2, host.AttackDamage);
            Assert.Equal(host.Card.Health + magnetic.Card.Health + 1, host.Health);
            Assert.Contains(direWolf, game.CurrentPlayer.BoardZone);
        }

        [Fact]
        public void Magnetic_DoesNotMergeIntoDormantMechanicalMinion()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion host = AddMinion(game.CurrentPlayer, "EX1_556");
            int hostAttack = host.AttackDamage;
            int hostHealth = host.Health;

            Play(game, MultiKeywordMechanicsTest.Hand(game, "MAW_026"), host);
            Assert.True(host.Untouchable);

            IPlayable magnetic = MultiKeywordMechanicsTest.Hand(game, "TTN_077");
            game.CurrentPlayer.UsedMana = 0;
            Assert.True(game.Process(LegalPlay(game, magnetic, zonePosition: host.ZonePosition)));

            Assert.True(host.Untouchable);
            Assert.Equal(hostAttack, host.AttackDamage);
            Assert.Equal(hostHealth, host.Health);
            Assert.Equal(2, game.CurrentPlayer.BoardZone.Count);
            Assert.Contains(host, game.CurrentPlayer.BoardZone);
            Assert.Contains(game.CurrentPlayer.BoardZone, minion => minion.Card.Id == "TTN_077");
        }

        [Fact]
        public void Magnetic_ProstheticHand_AttachesToUndeadButNotBeast()
        {
            Game undeadGame = MultiKeywordMechanicsTest.Create();
            Minion undead = AddMinion(undeadGame.CurrentPlayer, "DEEP_015");
            IPlayable prosthetic = MultiKeywordMechanicsTest.Hand(undeadGame, "DEEP_015");
            int undeadAttack = undead.AttackDamage;
            var undeadPlay = LegalPlay(undeadGame, prosthetic, zonePosition: undead.ZonePosition);
            Assert.True(undeadGame.Process(undeadPlay));
            Assert.Single(undeadGame.CurrentPlayer.BoardZone);
            Assert.True(undead.AttackDamage > undeadAttack);

            Game beastGame = MultiKeywordMechanicsTest.Create();
            Minion beast = AddMinion(beastGame.CurrentPlayer, "CS2_171");
            IPlayable separate = MultiKeywordMechanicsTest.Hand(beastGame, "DEEP_015");
            int beastAttack = beast.AttackDamage;
            Assert.True(beastGame.Process(LegalPlay(beastGame, separate, zonePosition: beast.ZonePosition)));
            Assert.Equal(2, beastGame.CurrentPlayer.BoardZone.Count);
            Assert.Equal(beastAttack, beast.AttackDamage);
        }

        [Fact]
        public void Magnetic_AbsorbentParasite_AttachesToBeast()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion beast = AddMinion(game.CurrentPlayer, "CS2_171");
            int attack = beast.AttackDamage;
            int health = beast.Health;
            IPlayable parasite = MultiKeywordMechanicsTest.Hand(game, "TTN_087");

            Assert.True(game.Process(LegalPlay(game, parasite, zonePosition: beast.ZonePosition)));

            Assert.Single(game.CurrentPlayer.BoardZone);
            Assert.Equal(attack + parasite.Card.ATK, beast.AttackDamage);
            Assert.Equal(health + parasite.Card.Health, beast.Health);
            Assert.True(beast.IsRush);
        }

        [Fact]
        public void Magnetic_ProstheticHandTransfersRebornToMechanicalHost()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion host = AddMinion(game.CurrentPlayer, "EX1_556");
            IPlayable prosthetic = MultiKeywordMechanicsTest.Hand(game, "DEEP_015");

            Assert.True(game.Process(LegalPlay(game, prosthetic, zonePosition: host.ZonePosition)));
            Assert.Equal(1, host[GameTag.REBORN]);

            DestroyWithLegalDamage(game, host);

            Minion reborn = Assert.Single(game.CurrentPlayer.BoardZone, minion => minion.Card.Id == "EX1_556");
            Assert.Equal("EX1_556", reborn.Card.Id);
            Assert.Equal(1, reborn.Health);
            Assert.Equal(1, reborn[GameTag.HAS_BEEN_REBORN]);
            Assert.Contains(game.CurrentPlayer.BoardZone, minion => minion.Card.Id == "skele21");
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Magnetic_ChillomaticFreezesItsCombatTarget(bool merged)
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion chillomatic = PlayMagnetic(game, "TTN_077", merged);
            Hero enemy = game.CurrentOpponent.Hero;

            AttackWith(game, chillomatic, enemy);

            Assert.True(enemy.IsFrozen);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Magnetic_FuriousFurnaceDamagesMinionsAdjacentToItsAttackTarget(bool merged)
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion furnace = PlayMagnetic(game, "TTN_471", merged);
            Minion left = AddMinion(game.CurrentOpponent, "CS2_182");
            Minion target = AddMinion(game.CurrentOpponent, "CS2_182");
            Minion right = AddMinion(game.CurrentOpponent, "CS2_182");
            int attack = furnace.AttackDamage;
            int leftHealth = left.Health;
            int targetHealth = target.Health;
            int rightHealth = right.Health;

            AttackWith(game, furnace, target);

            Assert.Equal(leftHealth - attack, left.Health);
            Assert.Equal(targetHealth - attack, target.Health);
            Assert.Equal(rightHealth - attack, right.Health);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Magnetic_NobleMinibotBuffsTheOnlyMinionInHandAfterAttacking(bool merged)
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion minibot = PlayMagnetic(game, "TTN_852", merged);
            ClearHand(game.CurrentPlayer);
            Minion held = Assert.IsType<Minion>(MultiKeywordMechanicsTest.Hand(game, "CS2_182"));
            int attack = held.AttackDamage;
            int health = held.Health;

            AttackWith(game, minibot, game.CurrentOpponent.Hero);

            Assert.Equal(attack + 1, held.AttackDamage);
            Assert.Equal(health + 1, held.Health);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Magnetic_CoppertailSnoopGetsCoinWhenItsAttackIsLethal(bool merged)
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion snoop = PlayMagnetic(game, "TTN_921", merged);
            ClearHand(game.CurrentPlayer);
            Minion defender = AddMinion(game.CurrentOpponent, "CS2_182");
            int health = snoop.Health;
            for (int i = 1; i < health; i++)
                MultiKeywordMechanicsTest.Damage(game, snoop, 1);

            AttackWith(game, snoop, defender);

            Assert.DoesNotContain(game.CurrentPlayer.BoardZone, minion => minion.Id == snoop.Id);
            Assert.Contains(game.CurrentPlayer.HandZone, card => card.Card.Id == "GAME_005");
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Magnetic_SpiderStealthLastsUntilItsNextTurn(bool merged)
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion spider = PlayMagnetic(game, "TTN_923", merged);

            Assert.True(spider.HasStealth);
            EndCurrentTurn(game);
            Assert.True(spider.HasStealth);
            EndCurrentTurn(game);
            Assert.False(spider.HasStealth);
        }

        [Theory]
        [InlineData("CORE_ULD_723")]
        [InlineData("JAM_007")]
        [InlineData("RLK_551")]
        [InlineData("RLK_554")]
        [InlineData("TLC_101")]
        [InlineData("TLC_443")]
        [InlineData("END_002")]
        public void Reborn_SelectedRootsRestoreOnceAtOneHealthAfterPublicDamage(string id)
        {
            Game game = MultiKeywordMechanicsTest.Create();
            IPlayable card = MultiKeywordMechanicsTest.Hand(game, id);
            Play(game, card);

            Minion current = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == id);
            Assert.Equal(0, current[GameTag.HAS_BEEN_REBORN]);
            DestroyWithLegalDamage(game, current);

            Minion restored = Assert.Single(game.CurrentPlayer.BoardZone, m => m.Card.Id == id);
            Assert.NotSame(current, restored);
            Assert.Equal(1, restored.Health);
            Assert.Equal(1, restored[GameTag.REBORN]);
            Assert.Equal(1, restored[GameTag.HAS_BEEN_REBORN]);
        }

        [Fact]
        public void Reborn_Rlk900BattlecryDeathStillRestoresOnce()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            IPlayable card = MultiKeywordMechanicsTest.Hand(game, "RLK_900");

            Play(game, card);

            Minion restored = Assert.Single(game.CurrentPlayer.BoardZone);
            Assert.Equal("RLK_900", restored.Card.Id);
            Assert.Equal(1, restored.Health);
            Assert.Equal(1, restored[GameTag.HAS_BEEN_REBORN]);
        }

        [Fact]
        public void Reborn_Rlk551DeathrattleDealsDamageOnceBeforeTheRebornCopy()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            IPlayable card = MultiKeywordMechanicsTest.Hand(game, "RLK_551");
            Play(game, card);
            Minion original = Assert.Single(game.CurrentPlayer.BoardZone);
            int enemyHealth = game.CurrentOpponent.Hero.Health;

            DestroyWithLegalDamage(game, original);

            Assert.Equal(enemyHealth - 3, game.CurrentOpponent.Hero.Health);
            Assert.Single(game.CurrentPlayer.BoardZone, m => m.Card.Id == "RLK_551" && m.Health == 1);
        }

        [Fact]
        public void Reborn_Rlk554DeathrattleSummonsTauntUndeadAlongsideRebornCopy()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            IPlayable card = MultiKeywordMechanicsTest.Hand(game, "RLK_554");
            Play(game, card);
            Minion original = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "RLK_554");

            DestroyWithLegalDamage(game, original);

            Assert.Single(game.CurrentPlayer.BoardZone, m => m.Card.Id == "RLK_554" && m.Health == 1);
            Assert.Contains(game.CurrentPlayer.BoardZone, m => m.Card.Id == "RLK_554t" && m.AttackDamage == 4 && m.Health == 4 && m.HasTaunt);
        }

        [Fact]
        public void Reborn_Tlc443DeathrattleSummonsTauntUndeadBeast()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            IPlayable card = MultiKeywordMechanicsTest.Hand(game, "TLC_443");
            Play(game, card);
            Minion original = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "TLC_443");

            DestroyWithLegalDamage(game, original);

            Assert.Single(game.CurrentPlayer.BoardZone, m => m.Card.Id == "TLC_443" && m.Health == 1);
            Assert.Contains(game.CurrentPlayer.BoardZone, m => m.Card.Id == "TLC_443t" && m.AttackDamage == 2 && m.Health == 2 && m.HasTaunt);
        }

        [Fact]
        public void Reborn_End002DeathrattleEquipsDagger()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            IPlayable card = MultiKeywordMechanicsTest.Hand(game, "END_002");
            Play(game, card);
            Minion original = game.CurrentPlayer.BoardZone.Single(m => m.Card.Id == "END_002");

            DestroyWithLegalDamage(game, original);

            Assert.NotNull(game.CurrentPlayer.Hero.Weapon);
            Assert.Equal(1, game.CurrentPlayer.Hero.Weapon.AttackDamage);
            Assert.Equal(2, game.CurrentPlayer.Hero.Weapon.Durability);
        }

        [Theory]
        [InlineData("REV_930", 3, true)]
        [InlineData("TLC_101", 5, false)]
        public void Enraged_GainsPrintedAttackWhileDamaged(string id, int expectedAttack, bool charge)
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion minion = MultiKeywordMechanicsTest.PlayMinion(game, id);

            MultiKeywordMechanicsTest.Damage(game, minion, 1);

            Assert.Equal(expectedAttack, minion.AttackDamage);
            Assert.Equal(charge, minion.HasCharge);
        }

        [Fact]
        public void Inspire_OrgrimmarAspirantIncreasesEquippedWeaponAttack()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion aspirant = MultiKeywordMechanicsTest.PlayMinion(game, "AT_066");
            var weapon = (Weapon)Entity.FromCard(game.CurrentPlayer, Cards.FromId("CS2_106"));
            game.CurrentPlayer.Hero.AddWeapon(weapon);
            int attack = weapon.AttackDamage;

            ActivateHeroPower(game);

            Assert.Equal(attack + 1, weapon.AttackDamage);
            Assert.NotNull(aspirant.ActivatedTrigger);
        }

        [Fact]
        public void Inspire_BoneguardLieutenantGainsOneHealth()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion minion = MultiKeywordMechanicsTest.PlayMinion(game, "AT_089");
            int health = minion.Health;

            ActivateHeroPower(game);

            Assert.Equal(health + 1, minion.Health);
        }

        [Fact]
        public void Inspire_TournamentMedicRestoresTwoHeroHealth()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            MultiKeywordMechanicsTest.Damage(game, game.CurrentPlayer.Hero, 3);
            MultiKeywordMechanicsTest.PlayMinion(game, "AT_091");
            int health = game.CurrentPlayer.Hero.Health;

            ActivateHeroPower(game);

            Assert.Equal(health + 2, game.CurrentPlayer.Hero.Health);
        }

        [Fact]
        public void Inspire_ArgentWatchmanCanAttackNormallyForTheTurn()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion minion = MultiKeywordMechanicsTest.PlayMinion(game, "AT_109");

            ActivateHeroPower(game);

            Assert.Equal(0, minion[GameTag.CANT_ATTACK]);
        }

        [Fact]
        public void Inspire_DalaranAspirantGainsSpellDamage()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            MultiKeywordMechanicsTest.PlayMinion(game, "WON_029");

            ActivateHeroPower(game);

            Assert.Equal(2, game.CurrentPlayer.CurrentSpellPower);
        }

        [Fact]
        public void Inspire_SpawnOfShadowsDealsFourDamageToEachHero()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            MultiKeywordMechanicsTest.PlayMinion(game, "WON_058");
            int friendlyHeroHealth = game.CurrentPlayer.Hero.Health;
            int enemyHeroHealth = game.CurrentOpponent.Hero.Health;

            ActivateHeroPower(game);

            Assert.Equal(friendlyHeroHealth - 4, game.CurrentPlayer.Hero.Health);
            Assert.Equal(enemyHeroHealth - 4, game.CurrentOpponent.Hero.Health);
        }

        [Fact]
        public void Inspire_ThunderBluffValiantBuffsTotems()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion valiant = MultiKeywordMechanicsTest.PlayMinion(game, "WON_085");
            Minion totem = AddMinion(game.CurrentPlayer, "CS2_050");
            int attack = totem.AttackDamage;

            ActivateHeroPower(game);

            Assert.Equal(attack + 2, totem.AttackDamage);
            Assert.NotNull(valiant.ActivatedTrigger);
        }

        [Fact]
        public void Inspire_MuklasChampionBuffsOtherMinions()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion other = AddMinion(game.CurrentPlayer, "CS2_182");
            MultiKeywordMechanicsTest.PlayMinion(game, "WON_328");
            int attack = other.AttackDamage;
            int health = other.Health;

            ActivateHeroPower(game);

            Assert.Equal(attack + 1, other.AttackDamage);
            Assert.Equal(health + 1, other.Health);
        }

        [Fact]
        public void Overkill_HalftimeScavengerGainsThreeArmorOnExcessAttackDamage()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion scavenger = AddMinion(game.CurrentPlayer, "TRL_010");
            Minion target = AddMinion(game.CurrentOpponent, "CS2_231");

            AttackWith(game, scavenger, target);

            Assert.Equal(3, game.CurrentPlayer.Hero.Armor);
        }

        [Fact]
        public void Overkill_TotemicSmashSummonsABasicTotem()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion target = AddMinion(game.CurrentOpponent, "CS2_231");
            IPlayable spell = MultiKeywordMechanicsTest.Hand(game, "TRL_012");

            Play(game, spell, target);

            Minion summoned = Assert.Single(game.CurrentPlayer.BoardZone);
            Assert.Contains(summoned.Card.Id, new[] { "CS2_050", "CS2_051", "CS2_052", "NEW1_009" });
        }

        [Fact]
        public void Overkill_SightlessRangerSummonsTwoBats()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion ranger = AddMinion(game.CurrentPlayer, "TRL_020");
            Minion target = AddMinion(game.CurrentOpponent, "CS2_231");

            AttackWith(game, ranger, target);

            Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "TRL_020t"));
        }

        [Fact]
        public void Overkill_IronhideDirehornSummonsFiveFiveRunt()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion direhorn = AddMinion(game.CurrentPlayer, "TRL_232");
            Minion target = AddMinion(game.CurrentOpponent, "CS2_231");

            AttackWith(game, direhorn, target);

            Assert.Contains(game.CurrentPlayer.BoardZone, m => m.Card.Id == "TRL_232t" && m.AttackDamage == 5 && m.Health == 5);
        }

        [Fact]
        public void Overkill_FarrakiBattleaxeBuffsTheOnlyMinionInHand()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion held = Assert.IsType<Minion>(MultiKeywordMechanicsTest.Hand(game, "CS2_182"));
            Minion target = AddMinion(game.CurrentOpponent, "CS2_231");
            var weapon = (Weapon)Entity.FromCard(game.CurrentPlayer, Cards.FromId("TRL_304"));
            game.CurrentPlayer.Hero.AddWeapon(weapon);
            int attack = held.AttackDamage;
            int health = held.Health;

            AttackHeroWithWeapon(game, target);

            Assert.Equal(attack + 2, held.AttackDamage);
            Assert.Equal(health + 2, held.Health);
        }

        [Fact]
        public void Overkill_SulthrazeGrantsAnotherHeroAttack()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion target = AddMinion(game.CurrentOpponent, "CS2_231");
            var weapon = (Weapon)Entity.FromCard(game.CurrentPlayer, Cards.FromId("TRL_325"));
            game.CurrentPlayer.Hero.AddWeapon(weapon);

            AttackHeroWithWeapon(game, target);

            Assert.Contains(game.CurrentPlayer.Options(), action =>
                action.PlayerTaskType == PlayerTaskType.HERO_ATTACK && action.Target == game.CurrentOpponent.Hero);
        }

        [Fact]
        public void Overkill_AkaliDrawsAndBuffsTheOnlyRushMinionInTheDeck()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            game.CurrentPlayer.DeckZone.GetAll().ToList().ForEach(card => game.CurrentPlayer.DeckZone.Remove(card));
            Entity.FromCard(game.CurrentPlayer, Cards.FromId("TRL_020"), zone: game.CurrentPlayer.DeckZone);
            Minion akali = AddMinion(game.CurrentPlayer, "TRL_329");
            Minion target = AddMinion(game.CurrentOpponent, "CS2_231");

            AttackWith(game, akali, target);

            Minion drawn = Assert.IsType<Minion>(Assert.Single(game.CurrentPlayer.HandZone));
            Assert.Equal("TRL_020", drawn.Card.Id);
            Assert.Equal(drawn.Card.ATK + 5, drawn.AttackDamage);
            Assert.Equal(drawn.Card.Health + 5, drawn.Health);
        }

        [Fact]
        public void Overkill_GurubashiChickenGainsFiveAttack()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion chicken = AddMinion(game.CurrentPlayer, "TRL_506");
            MultiKeywordMechanicsTest.Play(game, MultiKeywordMechanicsTest.Hand(game, "CS2_045"), chicken);
            chicken.IsExhausted = false;
            Minion target = AddMinion(game.CurrentOpponent, "CS2_231");
            int attack = chicken.AttackDamage;

            AttackWith(game, chicken, target);

            Assert.Equal(attack + 5, chicken.AttackDamage);
        }

        [Fact]
        public void Overkill_ArenaPatronSummonsAnotherPatron()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion patron = AddMinion(game.CurrentPlayer, "TRL_521");
            Minion target = AddMinion(game.CurrentOpponent, "CS2_231");

            AttackWith(game, patron, target);

            Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "TRL_521"));
        }

        private static void Play(Game game, IPlayable card, ICharacter target = null, int chooseOne = -1)
        {
            game.CurrentPlayer.UsedMana = 0;
            Assert.True(game.Process(LegalPlay(game, card, target, chooseOne)));
        }

        private static Minion PlayMagnetic(Game game, string id, bool merged)
        {
            if (!merged)
                return MultiKeywordMechanicsTest.PlayMinion(game, id);

            Minion host = AddMinion(game.CurrentPlayer, "EX1_556");
            IPlayable magnetic = MultiKeywordMechanicsTest.Hand(game, id);
            game.CurrentPlayer.UsedMana = 0;
            Assert.True(game.Process(LegalPlay(game, magnetic, zonePosition: host.ZonePosition)));
            return host;
        }

        private static void ClearHand(Controller controller)
        {
            foreach (IPlayable card in controller.HandZone.GetAll().ToArray())
                controller.HandZone.Remove(card);
        }

        private static void EndCurrentTurn(Game game)
        {
            PlayerTask action = game.CurrentPlayer.Options().FirstOrDefault(option =>
                option.PlayerTaskType == PlayerTaskType.END_TURN);
            Assert.NotNull(action);
            Assert.True(game.Process(action));
        }

        private static void ActivateHeroPower(Game game)
        {
            Minion target = AddMinion(game.CurrentOpponent, "CS2_231");
            PlayerTask action = game.CurrentPlayer.Options().FirstOrDefault(option =>
                option.PlayerTaskType == PlayerTaskType.HERO_POWER && option.Target == target);
            Assert.NotNull(action);
            Assert.True(game.Process(action));
        }

        private static void AttackWith(Game game, Minion attacker, ICharacter target)
        {
            attacker.IsExhausted = false;
            PlayerTask action = game.CurrentPlayer.Options().FirstOrDefault(option =>
                option.PlayerTaskType == PlayerTaskType.MINION_ATTACK && option.Source == attacker && option.Target == target);
            Assert.NotNull(action);
            Assert.True(game.Process(action));
        }

        private static void AttackHeroWithWeapon(Game game, ICharacter target)
        {
            game.CurrentPlayer.Hero.IsExhausted = false;
            PlayerTask action = game.CurrentPlayer.Options().FirstOrDefault(option =>
                option.PlayerTaskType == PlayerTaskType.HERO_ATTACK && option.Target == target);
            Assert.NotNull(action);
            Assert.True(game.Process(action));
        }

        private static PlayCardTask LegalPlay(Game game, IPlayable card, ICharacter target = null, int chooseOne = -1, int zonePosition = -1)
        {
            PlayCardTask action = game.CurrentPlayer.Options().OfType<PlayCardTask>().FirstOrDefault(option =>
                option.Source == card && option.Target == target && option.ChooseOne == chooseOne &&
                (zonePosition < 0 || option.ZonePosition == zonePosition));
            Assert.NotNull(action);
            return action;
        }

        private static Minion AddMinion(Controller controller, string id)
        {
            return (Minion)Entity.FromCard(controller, Cards.FromId(id), zone: controller.BoardZone);
        }

        private static void DestroyWithLegalDamage(Game game, Minion minion)
        {
            for (int i = 0; i < 5 && game.CurrentPlayer.BoardZone.Contains(minion); i++)
            {
                int amount = minion.HasDivineShield ? 1 : minion.Health <= 3 ? minion.Health : 6;
                MultiKeywordMechanicsTest.Damage(game, minion, amount);
            }
        }
    }
}
