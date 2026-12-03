using NUnit.Framework;
using PatiPatlatma.Arena;
using UnityEngine;
using static PatiPatlatma.Tests.EditMode.Arena.ArenaTestKit;

namespace PatiPatlatma.Tests.EditMode.Arena
{
    /// <summary>Tur ve maç akışı: son kalan kazanır, şampiyon, ani ölüm, yeni tur.</summary>
    public class MatchFlowTests
    {
        [Test]
        public void LastCatStanding_WinsTheRound()
        {
            var m = NewMatch(players: 4);
            for (int i = 1; i < 4; i++) m.Players[i].Crush();

            Run(m, 1.6f);                            // tur sonu bekleme süresi

            Assert.AreEqual(MatchState.Over, m.State);
            Assert.AreSame(m.Players[0], m.Winner);
            Assert.AreEqual(1, m.Players[0].Score);
            Assert.IsNull(m.Champion, "3 turluk maçta tek tur şampiyonluk değil.");
        }

        [Test]
        public void ReachingRequiredWins_MakesChampion_AndRaisesRoundOver()
        {
            var m = NewMatch(rules: new MatchRules { Wins = 1 });
            bool raised = false;
            m.RoundOver += () => raised = true;
            m.Players[1].Crush();

            Run(m, 1.6f);

            Assert.IsTrue(raised, "Arayüz RoundOver olayıyla haberdar edilir.");
            Assert.AreSame(m.Players[0], m.Champion);
        }

        [Test]
        public void NewRound_ResetsCatsToTheirCorners_WithFullHealth()
        {
            var m = NewMatch();
            var cat = m.Players[0];
            cat.TakeHit(null);
            cat.AddRange();
            Place(cat, 7, 6);

            m.NewRound();

            Assert.AreEqual(new Vector2Int(1, 1), cat.Cell);
            Assert.AreEqual(m.Rules.Hp, cat.Hp);
            Assert.AreEqual(2, cat.Range, "Güçlendirmeler tur başında sıfırlanır.");
            Assert.AreEqual(MatchState.Intro, m.State, "Tur geri sayımla başlar.");
        }

        [Test]
        public void SuddenDeath_FillsFromTheCorner_AndCrushesTheCatThere()
        {
            Random.InitState(1234);
            var m = new Match(new MatchRules { Time = 1 }, 0, false);
            for (int i = 0; i < 2; i++)
                m.Players.Add(new Player(i, i, 0, "Kedi" + i, Color.white) { Input = new ScriptedInput() });
            m.NewRound();                            // gerçek Salon haritası
            m.State = MatchState.Play;

            Run(m, 1.5f);                            // süre 1 sn; sarmal sol üst köşeden başlar

            Assert.AreEqual(1, m.Board.Cell(1, 1), "Köşe duvara dönmeli.");
            Assert.IsFalse(m.Players[0].Alive, "Köşedeki kedi ezilmeli.");
            Assert.IsTrue(m.Players[1].Alive, "Uzaktaki kedi henüz yaşıyor.");
        }

        [Test]
        public void IntroCountdown_KeepsCatsStill()
        {
            var m = NewMatch();
            m.NewRound();
            var input = new ScriptedInput();
            m.Players[0].Input = input;
            input.Walk(1, 0);

            Run(m, 1.0f);                            // geri sayım 2.4 sn

            Assert.AreEqual(0, input.Reads, "Geri sayımda girdi okunmaz.");
            Assert.AreEqual(new Vector2Int(1, 1), m.Players[0].Cell);
        }
    }
}
