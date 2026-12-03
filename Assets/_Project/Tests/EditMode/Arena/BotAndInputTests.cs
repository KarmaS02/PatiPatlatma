using NUnit.Framework;
using PatiPatlatma.Arena;
using PatiPatlatma.Arena.AI;
using UnityEngine;
using static PatiPatlatma.Tests.EditMode.Arena.ArenaTestKit;

namespace PatiPatlatma.Tests.EditMode.Arena
{
    /// <summary>Bot yapay zekâsı, IInputSource'un değiştirilebilirliği ve LAN harita kodlaması.</summary>
    public class BotAndInputTests
    {
        [Test]
        public void DangerMap_MarksBlastCells_WithTimeLeft()
        {
            var m = NewMatch();
            var cat = m.Players[0];
            Place(cat, 5, 5);
            m.DropBomb(cat);

            var map = BotPathing.DangerMap(m);

            Assert.AreEqual(ArenaConst.Fuse, map[ArenaConst.Key(5, 5)], 1e-4f);
            Assert.IsTrue(map.ContainsKey(ArenaConst.Key(7, 5)), "Menzil 2 içinde.");
            Assert.IsFalse(map.ContainsKey(ArenaConst.Key(8, 5)), "Menzil dışı güvenli.");
            Assert.IsFalse(map.ContainsKey(ArenaConst.Key(6, 6)), "Çapraz hücre güvenli.");
        }

        [Test]
        public void DangerMap_ChainedYarn_ExplodesWithTheEarlierOne()
        {
            var m = NewMatch();
            var a = m.Players[0];
            var b = m.Players[1];
            Place(a, 5, 5);
            m.DropBomb(a);                           // 2.2 sn
            m.Bombs[0].T = 0.5f;                     // yakında patlayacak
            Place(b, 7, 5);
            m.DropBomb(b);                           // a'nın alanında, 2.2 sn

            var map = BotPathing.DangerMap(m);

            Assert.AreEqual(0.5f, map[ArenaConst.Key(9, 5)], 1e-4f,
                "b'nin alanı da a ile birlikte (0.5 sn) yanacak sayılmalı.");
        }

        [Test]
        public void Bot_EscapesItsOwnYarn()
        {
            var m = NewMatch();
            var bot = m.Players[0];
            bot.IsBot = true;
            bot.Diff = 3;                            // Usta: hata payı yok
            bot.Input = new BotBrain();
            Place(bot, 7, 6);                        // açık alanın ortası
            m.DropBomb(bot);

            Run(m, ArenaConst.Fuse + 0.6f);

            Assert.AreEqual(m.Rules.Hp, bot.Hp, "Bot kendi yumağından kaçmalı.");
        }

        [Test]
        public void InputSource_CanBeSwappedMidMatch()
        {
            var m = NewMatch();
            var cat = m.Players[0];
            Place(cat, 7, 6);
            InputOf(cat).Walk(1, 0);
            Run(m, 0.2f);

            // LAN misafiri çıkınca olan şey: koltuktaki girdi bot ile değiştirilir, maç sürer.
            cat.Input = new BotBrain();
            cat.IsBot = true;
            Assert.DoesNotThrow(() => Run(m, 1f));
            Assert.IsInstanceOf<IInputSource>(cat.Input);
        }

        [Test]
        public void EveryDifficulty_IsDefined_FromEasyToMaster()
        {
            string[] names = { "Kolay", "Normal", "Zor", "Usta" };
            for (int i = 0; i < names.Length; i++) Assert.AreEqual(names[i], Difficulty.Get(i).Name);
            Assert.Greater(Difficulty.Get(0).Mistake, Difficulty.Get(3).Mistake, "Kolay bot daha çok hata yapar.");
        }

        [Test]
        public void Board_EncodeDecode_RoundTrip_ForLan()
        {
            Random.InitState(42);
            var def = ArenaDefs.All[2];              // Bahçe: tüneller var
            var host = Board.Generate(def);

            var guest = Board.Decode(def, host.EncodeCells(), host.EncodeSpecials(), host.EncodeVariants());

            Assert.AreEqual(host.EncodeCells(), guest.EncodeCells());
            Assert.AreEqual(host.EncodeSpecials(), guest.EncodeSpecials());
            for (int r = 0; r < ArenaConst.H; r++)
            for (int c = 0; c < ArenaConst.W; c++)
                Assert.AreEqual(host.IsTunnel(c, r), guest.IsTunnel(c, r));
        }
    }
}
