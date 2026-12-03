using NUnit.Framework;
using PatiPatlatma.Arena;
using UnityEngine;
using static PatiPatlatma.Tests.EditMode.Arena.ArenaTestKit;

namespace PatiPatlatma.Tests.EditMode.Arena
{
    /// <summary>Odaların özel zeminleri: kaygan su, kedi tüneli, yürüyen bant; lanetler.</summary>
    public class RoomMechanicsTests
    {
        [Test]
        public void Water_KeepsCatSliding_AfterKeyIsReleased()
        {
            var layout = OpenLayout();
            for (int c = 2; c <= 8; c++) layout[1][c] = 'w';   // (2..8, 1) su
            var m = NewMatch(layout: layout);
            var cat = m.Players[0];                              // (1,1)

            InputOf(cat).Walk(1, 0);
            Assert.IsTrue(RunUntil(m, () => cat.Cell.x >= 2, 2f), "Suya girmeli.");
            Run(m, 3 * Dt);                                      // kayma, sudaki ilk karede başlar
            Assert.IsNotNull(cat.Slide, "Suda kaymaya başlamalı.");
            InputOf(cat).Stop();                                 // tuş bırakıldı
            Run(m, 2f);

            Assert.GreaterOrEqual(cat.Cell.x, 8, "Tuş bırakılsa da suyun sonuna kadar kaymalı.");
        }

        [Test]
        public void Tunnel_TeleportsCat_ToTheOtherEnd()
        {
            var layout = OpenLayout();
            layout[1][3] = 'A';
            layout[9][11] = 'A';
            var m = NewMatch(layout: layout);
            var cat = m.Players[0];                              // (1,1)

            InputOf(cat).Walk(1, 0);
            bool arrived = RunUntil(m, () => cat.Cell == new Vector2Int(11, 9), 2f);

            Assert.IsTrue(arrived, "Aynı harfli tünelin öbür ucundan çıkmalı.");
        }

        [Test]
        public void Tunnel_DoesNotAllowYarn()
        {
            var layout = OpenLayout();
            layout[1][1] = 'A';
            layout[9][11] = 'A';
            var m = NewMatch(layout: layout);

            m.DropBomb(m.Players[0]);                            // kedi tünelin üstünde

            Assert.IsEmpty(m.Bombs);
            Assert.IsFalse(m.Board.Special(1, 1).AllowsBomb);
        }

        [Test]
        public void Conveyor_CarriesStandingCat()
        {
            var layout = OpenLayout();
            for (int c = 1; c <= 8; c++) layout[1][c] = '>';
            var m = NewMatch(layout: layout);
            var cat = m.Players[0];
            float x0 = cat.X;

            Run(m, 1.5f);                                        // tuşa basmadan

            Assert.Greater(cat.X, x0 + 1.5f, "Bant kediyi ok yönünde taşımalı.");
        }

        [Test]
        public void Conveyor_CarriesYarn()
        {
            var layout = OpenLayout();
            for (int c = 1; c <= 8; c++) layout[1][c] = '>';
            var m = NewMatch(layout: layout);
            var cat = m.Players[0];

            m.DropBomb(cat);
            InputOf(cat).Walk(0, 1);                             // kedi aşağı çekilir
            Run(m, 1.5f);

            Assert.AreEqual(1, m.Bombs.Count);
            Assert.Greater(m.Bombs[0].C, 1, "Yumak da bantla sağa gitmeli.");
        }

        [Test]
        public void ReverseCurse_FlipsDirection()
        {
            var m = NewMatch();
            var cat = m.Players[0];
            Place(cat, 7, 6);
            cat.ApplyCurse(CurseType.Ters);
            float x0 = cat.X;

            InputOf(cat).Walk(1, 0);                             // sağa bas
            Run(m, 0.3f);

            Assert.Less(cat.X, x0, "Ters yön lanetinde sola gitmeli.");
        }

        [Test]
        public void NoYarnCurse_BlocksDropping()
        {
            var m = NewMatch();
            var cat = m.Players[0];
            cat.ApplyCurse(CurseType.Yasak);

            InputOf(cat).Next = new InputFrame { Bomb = true };
            Run(m, 0.2f);

            Assert.IsEmpty(m.Bombs);
        }

        [Test]
        public void SneezeCurse_DropsYarnByItself()
        {
            var m = NewMatch();
            var cat = m.Players[0];
            cat.ApplyCurse(CurseType.Otomatik);

            Run(m, 0.1f);                                        // tuşa basmadan

            Assert.AreEqual(1, m.Bombs.Count);
        }
    }
}
