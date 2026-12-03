using NUnit.Framework;
using PatiPatlatma.Arena;
using UnityEngine;
using static PatiPatlatma.Tests.EditMode.Arena.ArenaTestKit;

namespace PatiPatlatma.Tests.EditMode.Arena
{
    /// <summary>Yumak bırakma, patlama alanı, kutu kırma ve zincirleme patlama.</summary>
    public class ExplosionTests
    {
        [Test]
        public void Blast_StopsAtWall_AndAtFirstCrate()
        {
            var layout = OpenLayout();
            layout[5][7] = '#';                      // (7,5) duvar: sağa giden alev burada durur
            var board = BoardFrom(layout);

            // (5,5)'ten menzil 3: merkez + yukarı/aşağı/sol 3'er + sağda yalnızca (6,5), çünkü (7,5) duvar
            var cells = ExplosionSystem.Blast(board, 5, 5, 3);

            Assert.Contains(new Vector2Int(5, 5), cells, "Merkez dahil.");
            Assert.Contains(new Vector2Int(6, 5), cells);
            Assert.IsFalse(cells.Contains(new Vector2Int(7, 5)), "Duvar alev almaz.");
            Assert.IsFalse(cells.Contains(new Vector2Int(8, 5)), "Duvarın arkasına geçmez.");
            Assert.Contains(new Vector2Int(2, 5), cells, "Sol tarafta menzil kadar gider.");
            Assert.IsFalse(cells.Contains(new Vector2Int(1, 5)), "Menzilden uzağa gitmez.");
        }

        [Test]
        public void Blast_HitsCrate_ButDoesNotPassIt()
        {
            var board = BoardFrom(OpenLayout());
            var g = board.EncodeCells().ToCharArray();
            g[5 * ArenaConst.W + 3] = '2';           // (3,5) kutu
            board.ApplyCells(new string(g));

            var cells = ExplosionSystem.Blast(board, 5, 5, 4);

            Assert.Contains(new Vector2Int(4, 5), cells);
            Assert.Contains(new Vector2Int(3, 5), cells, "Kutu alev alır.");
            Assert.IsFalse(cells.Contains(new Vector2Int(2, 5)), "Kutunun arkasına geçmez.");
        }

        [Test]
        public void Bomb_AfterFuse_BreaksCrate_AndCountsIt()
        {
            var m = NewMatch(rules: new MatchRules { Drops = 0 });
            var cat = m.Players[0];
            var g = m.Board.EncodeCells().ToCharArray();
            g[1 * ArenaConst.W + 3] = '2';           // (3,1) kutu
            m.Board.ApplyCells(new string(g));

            m.DropBomb(cat);                         // (1,1)'e yumak, menzil 2
            InputOf(cat).Walk(0, 1);                 // aşağı kaç
            Run(m, ArenaConst.Fuse + 0.1f);

            Assert.AreEqual(0, m.Board.Cell(3, 1), "Kutu kırılmalı.");
            Assert.AreEqual(1, cat.Stats.Boxes);
            Assert.IsEmpty(m.Bombs);
        }

        [Test]
        public void CatStandingInBlast_LosesOneHealth()
        {
            var m = NewMatch();
            var cat = m.Players[0];

            m.DropBomb(cat);                         // kendi yumağının üstünde bekler
            Run(m, ArenaConst.Fuse + 0.1f);

            Assert.AreEqual(m.Rules.Hp - 1, cat.Hp);
            Assert.IsTrue(cat.Alive);
        }

        [Test]
        public void Explosion_TriggersBombInItsPath_Immediately()
        {
            var m = NewMatch();
            var a = m.Players[0];
            var b = m.Players[1];
            Place(b, 3, 1);                          // ikinci kedi, ilk yumağın alanında

            m.DropBomb(a);                           // (1,1), 2.2 sn
            Run(m, 1.0f);
            m.DropBomb(b);                           // (3,1), kendi başına 1 sn sonra patlardı
            Assert.AreEqual(2, m.Bombs.Count);

            InputOf(a).Walk(0, 1);
            InputOf(b).Walk(0, 1);
            Run(m, ArenaConst.Fuse - 1.0f + 0.05f);  // ilk yumak patlar

            Assert.IsEmpty(m.Bombs, "İkinci yumak zincirle aynı anda patlamalı.");
        }

        [Test]
        public void DropBomb_RespectsYarnLimit_AndOnePerCell()
        {
            var m = NewMatch();
            var cat = m.Players[0];

            m.DropBomb(cat);
            m.DropBomb(cat);                         // aynı hücre
            Assert.AreEqual(1, m.Bombs.Count, "Bir hücrede tek yumak.");

            Place(cat, 3, 1);
            m.DropBomb(cat);                         // başka hücre ama hakkı 1
            Assert.AreEqual(1, m.Bombs.Count, "Yumak hakkı dolu.");

            cat.AddBomb();
            m.DropBomb(cat);
            Assert.AreEqual(2, m.Bombs.Count, "Yumak güçlendirmesinden sonra ikinci yumak.");
        }
    }
}
