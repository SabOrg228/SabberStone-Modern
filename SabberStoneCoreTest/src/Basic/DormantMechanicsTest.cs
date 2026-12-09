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
    public sealed class DormantMechanicsTest
    {
        [Fact]
        public void ImprisonedObserver_WakesAfterTwoOwnerTurns()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion observer = MultiKeywordMechanicsTest.PlayMinion(game, "BT_004");

            Assert.True(observer.Untouchable);
            Assert.Equal(0, game.CurrentPlayer.BoardZone.CountExceptUntouchables);
            EndTurn(game);
            EndTurn(game);
            Assert.True(observer.Untouchable);

            EndTurn(game);
            EndTurn(game);
            Assert.False(observer.Untouchable);
            Assert.Equal(1, game.CurrentPlayer.BoardZone.CountExceptUntouchables);
        }

        [Fact]
        public void ImprisonedObserver_KeepsSummoningSicknessUntilItsNextOwnerTurn()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion enemy = Summon(game.CurrentOpponent, "CS2_182");
            Minion observer = MultiKeywordMechanicsTest.PlayMinion(game, "BT_004");

            CompleteOwnerTurn(game, observer.Controller);
            CompleteOwnerTurn(game, observer.Controller);

            Assert.False(observer.Untouchable);
            Assert.DoesNotContain(game.CurrentPlayer.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.MINION_ATTACK && option.Source == observer);

            CompleteOwnerTurn(game, observer.Controller);

            PlayerTask attack = Assert.Single(game.CurrentPlayer.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                option.Source == observer && option.Target == enemy);
            Assert.True(game.Process(attack));
            Assert.DoesNotContain(enemy, game.CurrentOpponent.BoardZone);
        }

        [Fact]
        public void SleepingChargeWindfuryMinion_ResetsAttackCountWhenItWakes()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion alAkir = MultiKeywordMechanicsTest.PlayMinion(game, "NEW1_010");
            Controller owner = alAkir.Controller;
            ICharacter enemyHero = game.CurrentOpponent.Hero;

            PlayerTask firstAttack = Assert.Single(game.CurrentPlayer.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                option.Source == alAkir && option.Target == enemyHero);
            Assert.True(game.Process(firstAttack));
            Assert.Equal(1, alAkir.NumAttacksThisTurn);

            DormantMechanics.PutToSleep(alAkir, 3);
            Assert.True(alAkir.Untouchable);
            for (int i = 0; i < 3; i++)
                CompleteOwnerTurn(game, owner);

            Assert.False(alAkir.Untouchable);
            Assert.Equal(0, alAkir.NumAttacksThisTurn);
            PlayerTask secondAttack = Assert.Single(game.CurrentPlayer.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                option.Source == alAkir && option.Target == enemyHero);
            Assert.True(game.Process(secondAttack));

            PlayerTask thirdAttack = Assert.Single(game.CurrentPlayer.Options(), option =>
                option.PlayerTaskType == PlayerTaskType.MINION_ATTACK &&
                option.Source == alAkir && option.Target == enemyHero);
            Assert.True(game.Process(thirdAttack));
            Assert.Equal(2, alAkir.NumAttacksThisTurn);
        }

        [Theory]
        [InlineData("BT_004", 2)]
        [InlineData("BT_009", 2)]
        [InlineData("BT_121", 2)]
        [InlineData("BT_127", 2)]
        [InlineData("BT_156", 2)]
        [InlineData("BT_211", 2)]
        [InlineData("BT_258", 2)]
        [InlineData("BT_305", 2)]
        [InlineData("BT_934", 2)]
        [InlineData("CORE_BT_156", 2)]
        [InlineData("TSC_007", 1)]
        [InlineData("TSC_013", 1)]
        [InlineData("TSC_647", 1)]
        [InlineData("YOP_010", 2)]
        [InlineData("YOP_021", 2)]
        [InlineData("TIME_046", 3)]
        [InlineData("WON_146", 2)]
        [InlineData("WC_035", 2)]
        [InlineData("TOY_647", 2)]
        public void StartingDormantRoots_UseTheirNativeOwnerTurnDuration(string id, int turns)
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion minion = MultiKeywordMechanicsTest.PlayMinion(game, id);

            Assert.True(minion.Untouchable);
            Assert.Equal(1, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == id));
            Assert.Equal(0, game.CurrentPlayer.BoardZone.CountExceptUntouchables);
            Assert.Empty(game.CurrentPlayer.BoardZone.GetAll());

            for (int i = 0; i < turns; i++)
            {
                CompleteOwnerTurn(game, minion.Controller);
                Assert.Equal(i == turns - 1, !minion.Untouchable);
            }

            Assert.Equal(1, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == id));
            Assert.Equal(game.CurrentPlayer.BoardZone.Count, game.CurrentPlayer.BoardZone.CountExceptUntouchables);
            Assert.Contains(minion, game.CurrentPlayer.BoardZone.GetAll());
        }

        [Fact]
        public void ImprisonedObserver_DealsTwoToActiveEnemyMinionsOnWake()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion enemy = Summon(game.CurrentOpponent, "CS2_182");
            Minion observer = MultiKeywordMechanicsTest.PlayMinion(game, "BT_004");

            CompleteOwnerTurn(game, observer.Controller);
            CompleteOwnerTurn(game, observer.Controller);

            Assert.Equal(enemy.BaseHealth - 2, enemy.Health);
            Assert.False(observer.Untouchable);
        }

        [Fact]
        public void ImprisonedSungill_SummonsTwoMurlocsOnWake()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion sungill = MultiKeywordMechanicsTest.PlayMinion(game, "BT_009");

            CompleteOwnerTurn(game, sungill.Controller);
            CompleteOwnerTurn(game, sungill.Controller);

            Assert.Equal(2, game.CurrentPlayer.BoardZone.Count(m => m.Card.Id == "BT_009t"));
        }

        [Fact]
        public void ImprisonedGanarg_EquipsThreeAttackTwoDurabilityWeaponOnWake()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion ganarg = MultiKeywordMechanicsTest.PlayMinion(game, "BT_121");

            CompleteOwnerTurn(game, ganarg.Controller);
            CompleteOwnerTurn(game, ganarg.Controller);

            Assert.Equal(3, game.CurrentPlayer.Hero.Weapon.AttackDamage);
            Assert.Equal(2, game.CurrentPlayer.Hero.Weapon.Durability);
        }

        [Fact]
        public void ImprisonedSatyr_ReducesOneRandomHandMinionCostByFiveOnWake()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            IPlayable held = MultiKeywordMechanicsTest.Hand(game, "CS2_182");
            int expected = System.Math.Max(0, held.Card.Cost - 5);
            Minion satyr = MultiKeywordMechanicsTest.PlayMinion(game, "BT_127");

            // Isolate the selected card from automatic turn draws, so the random
            // hand target is deterministic and the payload has only one candidate.
            foreach (IPlayable card in game.CurrentPlayer.DeckZone.GetAll())
                game.CurrentPlayer.DeckZone.Remove(card);

            CompleteOwnerTurn(game, satyr.Controller);
            CompleteOwnerTurn(game, satyr.Controller);

            Assert.Equal(expected, held.Cost);
        }

        [Fact]
        public void ImprisonedFelmaw_AttacksOneLivingEnemyOnWake()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion enemy = Summon(game.CurrentOpponent, "CS2_182");
            Hero enemyHero = game.CurrentOpponent.Hero;
            Minion felmaw = MultiKeywordMechanicsTest.PlayMinion(game, "BT_211");

            CompleteOwnerTurn(game, felmaw.Controller);
            CompleteOwnerTurn(game, felmaw.Controller);

            Assert.Contains((enemy.Damage, enemyHero.Damage), new[] { (5, 0), (0, 5) });
        }

        [Fact]
        public void ImprisonedScrapImp_BuffsMinionsInHandOnWake()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion held = Assert.IsType<Minion>(MultiKeywordMechanicsTest.Hand(game, "CS2_182"));
            int attack = held.AttackDamage;
            int health = held.BaseHealth;
            Minion imp = MultiKeywordMechanicsTest.PlayMinion(game, "BT_305");

            CompleteOwnerTurn(game, imp.Controller);
            CompleteOwnerTurn(game, imp.Controller);

            Assert.Equal(attack + 2, held.AttackDamage);
            Assert.Equal(health + 2, held.BaseHealth);
        }

        [Fact]
        public void ImprisonedAntaen_SplitsTenDamageAcrossEnemyHeroAndMinionOnWake()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion enemy = Summon(game.CurrentOpponent, "CS2_182");
            Minion antaen = MultiKeywordMechanicsTest.PlayMinion(game, "BT_934");

            CompleteOwnerTurn(game, antaen.Controller);
            CompleteOwnerTurn(game, antaen.Controller);

            int damage = 30 - game.CurrentOpponent.Hero.Health + enemy.Damage;
            Assert.Equal(10, damage);
        }

        [Fact]
        public void Soridormi_ReducesAllDragonsInHandByFourOnWake()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            IPlayable dragon = MultiKeywordMechanicsTest.Hand(game, "EX1_284");
            IPlayable other = MultiKeywordMechanicsTest.Hand(game, "CS2_182");
            int dragonCost = dragon.Cost;
            int otherCost = other.Cost;
            Minion soridormi = MultiKeywordMechanicsTest.PlayMinion(game, "WON_146");

            CompleteOwnerTurn(game, soridormi.Controller);
            CompleteOwnerTurn(game, soridormi.Controller);

            Assert.Equal(System.Math.Max(0, dragonCost - 4), dragon.Cost);
            Assert.Equal(otherCost, other.Cost);
        }

        [Fact]
        public void Naralex_AddsOnlyFromTheOriginalFiveDreamCardsWhileDormant()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion naralex = MultiKeywordMechanicsTest.PlayMinion(game, "WC_035");
            Controller owner = naralex.Controller;
            string[] dreamPool = { "DREAM_01", "DREAM_02", "DREAM_03", "DREAM_04", "DREAM_05" };

            Assert.NotNull(naralex.ActivatedTrigger);
            EndTurn(game);
            Assert.Contains(owner.HandZone, card => dreamPool.Contains(card.Card.Id));
            Assert.True(naralex.Untouchable);
        }

        [Fact]
        public void Magtheridon_DamagesAllEnemiesAtOwnerEndOnlyWhileDormant()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion magtheridon = MultiKeywordMechanicsTest.PlayMinion(game, "TOY_647");
            Controller enemy = magtheridon.Controller.Opponent;

            Assert.NotNull(magtheridon.ActivatedTrigger);
            EndTurn(game);
            Assert.Equal(27, enemy.Hero.Health);
            Assert.True(magtheridon.Untouchable);

            CompleteOwnerTurn(game, magtheridon.Controller);
            CompleteOwnerTurn(game, magtheridon.Controller);
            Assert.False(magtheridon.Untouchable);
            int health = enemy.Hero.Health;
            EndTurn(game);
            Assert.Equal(health, enemy.Hero.Health);
        }

        [Fact]
        public void ImprisonedCelestial_SpellburstIsSuspendedUntilWake()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion celestial = MultiKeywordMechanicsTest.PlayMinion(game, "YOP_010");
            Minion ally = Summon(game.CurrentPlayer, "CS2_182");
            MultiKeywordMechanicsTest.Play(game, MultiKeywordMechanicsTest.Hand(game, "GIL_654"));
            Assert.False(celestial.HasDivineShield);
            Assert.Equal(ally.BaseHealth - 1, ally.Health);

            CompleteOwnerTurn(game, celestial.Controller);
            CompleteOwnerTurn(game, celestial.Controller);
            int health = ally.Health;
            MultiKeywordMechanicsTest.Play(game, MultiKeywordMechanicsTest.Hand(game, "GIL_654"));

            Assert.Equal(health - 1, ally.Health);
            Assert.True(celestial.HasDivineShield);
            Assert.True(ally.HasDivineShield);
        }

        [Theory]
        [InlineData("MAW_026", 3)]
        [InlineData("TOY_644", 2)]
        [InlineData("BT_737", 2)]
        public void SelectedDormantEffects_PreserveTargetBuffsAndDamage(string sourceId, int turns)
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion target = Summon(game.CurrentOpponent, "CS2_182");
            target.AttackDamage += 2;
            target.BaseHealth += 2;
            target.Damage = 1;
            int attack = target.AttackDamage;
            int health = target.BaseHealth;
            int damage = target.Damage;
            IPlayable source = MultiKeywordMechanicsTest.Hand(game, sourceId);

            MultiKeywordMechanicsTest.Play(game, source, target);
            Assert.True(target.Untouchable);
            Assert.Equal(attack, target.AttackDamage);
            Assert.Equal(health, target.BaseHealth);
            Assert.Equal(damage, target.Damage);

            for (int i = 0; i < turns; i++)
                CompleteOwnerTurn(game, target.Controller);

            Assert.False(target.Untouchable);
            Assert.Equal(attack, target.AttackDamage);
            Assert.Equal(health, target.BaseHealth);
            Assert.Equal(damage, target.Damage);
        }

        [Fact]
        public void SelectedDormantEffect_SuspendsAndRestoresAdjacentAuraWhenWolfSleeps()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion yeti = Summon(game.CurrentPlayer, "CS2_182");
            int baseAttack = yeti.AttackDamage;
            Minion wolf = MultiKeywordMechanicsTest.PlayMinion(game, "EX1_162");
            Assert.Equal(baseAttack + 1, yeti.AttackDamage);

            MultiKeywordMechanicsTest.Play(game, MultiKeywordMechanicsTest.Hand(game, "MAW_026"), wolf);
            Assert.True(wolf.Untouchable);
            Assert.Equal(baseAttack, yeti.AttackDamage);

            for (int i = 0; i < 3; i++)
                CompleteOwnerTurn(game, wolf.Controller);

            Assert.False(wolf.Untouchable);
            Assert.Equal(baseAttack + 1, yeti.AttackDamage);
        }

        [Fact]
        public void SelectedDormantEffect_SuspendsAndRestoresNeighborBuffWhenNeighborSleeps()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion wolf = MultiKeywordMechanicsTest.PlayMinion(game, "EX1_162");
            Minion yeti = Summon(game.CurrentPlayer, "CS2_182");
            int baseAttack = yeti.Card.ATK;
            Assert.Equal(baseAttack + 1, yeti.AttackDamage);

            MultiKeywordMechanicsTest.Play(game, MultiKeywordMechanicsTest.Hand(game, "MAW_026"), yeti);
            Assert.True(yeti.Untouchable);
            Assert.Equal(baseAttack, yeti.AttackDamage);

            for (int i = 0; i < 3; i++)
                CompleteOwnerTurn(game, yeti.Controller);

            Assert.False(yeti.Untouchable);
            Assert.Equal(baseAttack + 1, yeti.AttackDamage);
        }

        [Fact]
        public void DormantTarget_IsExcludedFromCombatTargetsAndAreaDamage()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion observer = Summon(game.CurrentOpponent, "BT_004");
            Minion active = Summon(game.CurrentOpponent, "CS2_200");
            Minion attacker = Summon(game.CurrentPlayer, "CS2_182");
            attacker.IsExhausted = false;

            Assert.Empty(game.CurrentOpponent.BoardZone.GetAll(m => m.Card.Id == "BT_004"));
            Assert.DoesNotContain(game.CurrentPlayer.Options(), o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == attacker && o.Target == observer);
            Assert.Contains(game.CurrentPlayer.Options(), o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == attacker && o.Target == game.CurrentOpponent.Hero);

            MultiKeywordMechanicsTest.Play(game, MultiKeywordMechanicsTest.Hand(game, "CS2_032"));
            Assert.Equal(observer.BaseHealth, observer.Health);
            Assert.Equal(active.BaseHealth - 5, active.Health);
        }

        [Fact]
        public void DormantSpellpower_AuraAndCountdownAreIsolatedAcrossClones()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion aura = MultiKeywordMechanicsTest.PlayMinion(game, "CS2_122");
            Minion target = MultiKeywordMechanicsTest.PlayMinion(game, "YOP_021");
            Assert.Equal(0, game.CurrentPlayer.CurrentSpellPower);
            Assert.Equal(target.Card.ATK, target.AttackDamage);

            IPlayable sleep = MultiKeywordMechanicsTest.Hand(game, "MAW_026");
            MultiKeywordMechanicsTest.Play(game, sleep, aura);
            Assert.True(aura.Untouchable);

            Game clone = game.Clone(resetRandomSeed: false);
            Minion cloneAura = (Minion)clone.IdEntityDic[aura.Id];
            Minion cloneTarget = (Minion)clone.IdEntityDic[target.Id];
            Assert.True(cloneAura.Untouchable);
            Assert.True(cloneTarget.Untouchable);
            Assert.Equal(0, clone.CurrentPlayer.CurrentSpellPower);

            CompleteOwnerTurn(clone, cloneAura.Controller);
            CompleteOwnerTurn(clone, cloneAura.Controller);
            CompleteOwnerTurn(clone, cloneAura.Controller);
            Assert.False(cloneAura.Untouchable);
            Assert.Equal(2, clone.CurrentPlayer.CurrentSpellPower);
            Assert.True(aura.Untouchable);
            Assert.Equal(0, game.CurrentPlayer.CurrentSpellPower);
        }

        [Fact]
        public void DirectSummon_InitializesDormancyAndCountsTheBoardSlot()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion observer = Summon(game.CurrentPlayer, "BT_004");

            Assert.True(observer.Untouchable);
            Assert.Equal(1, game.CurrentPlayer.BoardZone.Count);
            Assert.Equal(0, game.CurrentPlayer.BoardZone.CountExceptUntouchables);
            Assert.Empty(game.CurrentPlayer.BoardZone.GetAll());
        }

        [Fact]
        public void BouncedAwakenedMinionStartsDormantAgainWhenReplayed()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion observer = MultiKeywordMechanicsTest.PlayMinion(game, "BT_004");
            CompleteOwnerTurn(game, observer.Controller);
            CompleteOwnerTurn(game, observer.Controller);

            MultiKeywordMechanicsTest.Play(game, MultiKeywordMechanicsTest.Hand(game, "EX1_144"), observer);
            Assert.False(observer.Untouchable);
            MultiKeywordMechanicsTest.Play(game, observer);

            Assert.True(observer.Untouchable);
            Assert.Equal(0, game.CurrentPlayer.BoardZone.CountExceptUntouchables);
        }

        [Fact]
        public void AwakenedMinionCanBeTransformedWithoutCarryingDormantState()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion observer = MultiKeywordMechanicsTest.PlayMinion(game, "BT_004");
            CompleteOwnerTurn(game, observer.Controller);
            CompleteOwnerTurn(game, observer.Controller);

            MultiKeywordMechanicsTest.Play(game, MultiKeywordMechanicsTest.Hand(game, "CS2_022"), observer);

            Minion sheep = Assert.Single(game.CurrentPlayer.BoardZone, minion => minion.Card.Id == "CS2_tk1");
            Assert.False(sheep.Untouchable);
        }

        [Fact]
        public void GangplankDiver_IsImmuneDuringItsRushAttackAfterWaking()
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion enemy = Summon(game.CurrentOpponent, "CS2_182");
            Minion diver = MultiKeywordMechanicsTest.PlayMinion(game, "TSC_007");

            CompleteOwnerTurn(game, diver.Controller);

            PlayerTask attack = game.CurrentPlayer.Options().FirstOrDefault(o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == diver && o.Target == enemy);
            Assert.NotNull(attack);
            Assert.True(game.Process(attack));
            Assert.Equal(4, diver.Health);
            Assert.False(enemy.Zone == game.CurrentOpponent.BoardZone);
        }

        [Theory]
        [InlineData("BT_156", 2)]
        [InlineData("CORE_BT_156", 2)]
        [InlineData("TSC_013", 1)]
        [InlineData("TSC_647", 1)]
        public void DormantRushMinion_CanAttackEnemyMinionImmediatelyOnWake(string id, int turns)
        {
            Game game = MultiKeywordMechanicsTest.Create();
            Minion enemy = Summon(game.CurrentOpponent, "CS2_182");
            Minion diver = MultiKeywordMechanicsTest.PlayMinion(game, id);

            Assert.DoesNotContain(game.CurrentPlayer.Options(), o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == diver);
            for (int i = 0; i < turns; i++)
                CompleteOwnerTurn(game, diver.Controller);

            PlayerTask attack = game.CurrentPlayer.Options().FirstOrDefault(o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source == diver && o.Target == enemy);
            Assert.NotNull(attack);
            Assert.True(game.Process(attack));
            if (diver.Poisonous)
                Assert.False(enemy.Zone == game.CurrentOpponent.BoardZone);
            else
                Assert.Equal(enemy.BaseHealth - diver.AttackDamage, enemy.Health);
        }

        private static Minion Summon(Controller controller, string id)
        {
            return (Minion)Entity.FromCard(controller, Cards.FromId(id), zone: controller.BoardZone);
        }

        private static void CompleteOwnerTurn(Game game, Controller owner)
        {
            do
                EndTurn(game);
            while (game.CurrentPlayer != owner);
        }

        private static void EndTurn(Game game)
        {
            PlayerTask endTurn = game.CurrentPlayer.Options().Single(o => o.PlayerTaskType == PlayerTaskType.END_TURN);
            Assert.True(game.Process(endTurn));
        }
    }
}
