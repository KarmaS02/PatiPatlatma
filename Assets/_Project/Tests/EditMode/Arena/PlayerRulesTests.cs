using System.Collections.Generic;
using NUnit.Framework;
using PatiPatlatma.Arena;
using UnityEngine;

namespace PatiPatlatma.Tests.EditMode.Arena
{
    /// <summary>Kedinin can, kalkan, güçlendirme ve lanet kuralları (kapsülleme ve çok biçimlilik).</summary>
    public class PlayerRulesTests
    {
        private static Player NewCat(int hp = 3)
        {
            var p = new Player(0, 0, 0, "Turuncu", Color.white);
            p.ResetForRound(new Vector2Int(1, 1), hp);
            return p;
        }

        [Test]
        public void TakeHit_WithShield_LosesShieldNotHealth()
        {
            var p = NewCat();
            p.GiveShield();

            Assert.IsTrue(p.TakeHit(null));

            Assert.IsFalse(p.Shield, "Kalkan harcanmalı.");
            Assert.AreEqual(3, p.Hp, "Kalkan varken can gitmemeli.");
        }

        [Test]
        public void TakeHit_WhileInvulnerable_IsIgnored()
        {
            var p = NewCat();
            p.TakeHit(null);              // 1 can gider, kısa dokunulmazlık başlar

            Assert.IsFalse(p.TakeHit(null), "Dokunulmazken ikinci vuruş sayılmamalı.");
            Assert.AreEqual(2, p.Hp);
        }

        [Test]
        public void TakeHit_OnLastHealth_KillsAndCreditsAttacker()
        {
            var victim = NewCat(hp: 1);
            var attacker = NewCat();

            victim.TakeHit(attacker);

            Assert.IsFalse(victim.Alive);
            Assert.AreEqual(1, victim.Stats.Deaths);
            Assert.AreEqual(1, attacker.Stats.Kills, "Elemeyi yapan kediye yazılmalı.");
        }

        [Test]
        public void Crush_IgnoresShield()
        {
            var p = NewCat();
            p.GiveShield();

            p.Crush();

            Assert.IsFalse(p.Alive, "Ani ölüm duvarından kalkan da kurtarmaz.");
        }

        [Test]
        public void PowerUpStats_StopAtTheirLimits()
        {
            var p = NewCat();
            for (int i = 0; i < 20; i++)
            {
                p.AddBomb();
                p.AddRange();
                p.AddSpeed();
            }

            Assert.AreEqual(6, p.MaxBombs);
            Assert.AreEqual(7, p.Range);
            Assert.AreEqual(ArenaConst.MaxSpeed, p.Speed, 1e-4f);
        }

        [Test]
        public void Heal_NeverGoesAboveStartingHealth()
        {
            var p = NewCat(hp: 3);
            p.Heal(3);
            Assert.AreEqual(3, p.Hp);
        }

        [Test]
        public void EachPowerUp_AppliesItsOwnEffect_ThroughTheSameCall()
        {
            var rules = new MatchRules();
            var p = NewCat();
            p.TakeHit(null); // Kalp'in etkisi görülsün diye bir can eksik başla
            p.Inv = 0;

            // Hepsi PowerUp olarak tutulur ve aynı Apply çağrısıyla uygulanır (çok biçimlilik).
            var all = new List<PowerUp>
            {
                new BombUp(0, 0), new RangeUp(0, 0), new SpeedUp(0, 0),
                new Heal(0, 0), new Shield(0, 0), new Kick(0, 0), new Curse(0, 0),
            };
            foreach (var u in all) u.Apply(p, rules);

            Assert.AreEqual(2, p.MaxBombs, "Yumak");
            Assert.AreEqual(3, p.Range, "Menzil");
            Assert.Greater(p.Speed, ArenaConst.BaseSpeed, "Balık");
            Assert.AreEqual(3, p.Hp, "Kalp");
            Assert.IsTrue(p.Shield, "Kalkan");
            Assert.IsTrue(p.CanKick, "Tekme");
            Assert.IsNotNull(p.Curse, "Tüy yumağı");
            Assert.IsTrue(new Curse(0, 0).Bad);
            Assert.IsFalse(new BombUp(0, 0).Bad);
        }

        [Test]
        public void Curse_WearsOffAfterEightSeconds()
        {
            var p = NewCat();
            p.ApplyCurse(CurseType.Ters);

            Assert.IsFalse(p.TickCurse(7.9f));
            Assert.AreEqual(CurseType.Ters, p.Curse);
            Assert.IsTrue(p.TickCurse(0.2f));
            Assert.IsNull(p.Curse);
        }

        [Test]
        public void PowerUpDrops_WithCurseOff_NeverDropsCurse()
        {
            Random.InitState(7);
            var rules = new MatchRules { Curse = false };

            for (int i = 0; i < 2000; i++)
                Assert.IsNotInstanceOf<Curse>(PowerUpDrops.Random(0, 0, rules));
        }

        [Test]
        public void PowerUpDrops_ProducesEveryKind()
        {
            Random.InitState(7);
            var seen = new HashSet<string>();
            for (int i = 0; i < 2000; i++) seen.Add(PowerUpDrops.Random(0, 0, new MatchRules()).Icon);

            CollectionAssert.IsSubsetOf(new[] { "yarn", "range", "fish", "heart", "shield", "kick", "curse" }, seen);
        }
    }
}
