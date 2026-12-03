using System.Collections.Generic;
using PatiPatlatma.Arena;
using UnityEngine;

namespace PatiPatlatma.Tests.EditMode.Arena
{
    /// <summary>
    /// Testlerde kediyi yöneten sahte girdi: ne söylenirse onu yapar. <see cref="IInputSource"/>'un
    /// dördüncü uygulamasıdır; model bunu klavye ya da bottan ayırt etmez.
    /// </summary>
    internal sealed class ScriptedInput : IInputSource
    {
        public InputFrame Next;
        public int Reads;

        public InputFrame Read(Player self, Match match, float dt)
        {
            Reads++;
            return Next;
        }

        public void Walk(int dx, int dy) => Next = new InputFrame { Dx = dx, Dy = dy };
        public void Stop() => Next = InputFrame.None;
    }

    /// <summary>
    /// Test maçı kurar: kenarları duvar, içi boş (kutusuz) 15x13 harita. Rastgelelik sabit tohumla başlar,
    /// böylece her çalıştırmada aynı sonuç çıkar.
    /// </summary>
    internal static class ArenaTestKit
    {
        public const float Dt = 1f / 60f;

        /// <summary>Kenarları duvar, içi boş zemin ('_' : kutu çıkmaz) harita.</summary>
        public static char[][] OpenLayout()
        {
            var rows = new char[ArenaConst.H][];
            for (int r = 0; r < ArenaConst.H; r++)
            {
                rows[r] = new char[ArenaConst.W];
                for (int c = 0; c < ArenaConst.W; c++)
                    rows[r][c] = r == 0 || c == 0 || r == ArenaConst.H - 1 || c == ArenaConst.W - 1 ? '#' : '_';
            }
            return rows;
        }

        public static Board BoardFrom(char[][] layout)
        {
            var lines = new string[layout.Length];
            for (int i = 0; i < layout.Length; i++) lines[i] = new string(layout[i]);
            return Board.Generate(new ArenaDef("test", "Test", "salon", "Test", "Test haritası", lines));
        }

        /// <summary>
        /// İki (ya da daha çok) kedili, oynanır durumda maç. Kediler doğma köşelerindedir:
        /// 0 → (1,1), 1 → (13,11), 2 → (13,1), 3 → (1,11). Her kedinin girdisi <see cref="ScriptedInput"/>.
        /// </summary>
        public static Match NewMatch(int players = 2, char[][] layout = null, MatchRules rules = null)
        {
            Random.InitState(1234);
            var m = new Match(rules ?? new MatchRules(), 0, false);
            for (int i = 0; i < players; i++)
                m.Players.Add(new Player(i, i, 0, "Kedi" + i, Color.white) { Input = new ScriptedInput() });
            m.NewRound();
            m.SetRemoteRound(BoardFrom(layout ?? OpenLayout()), m.RoundNo); // rastgele kutulu oda yerine test haritası
            m.State = MatchState.Play;
            return m;
        }

        public static ScriptedInput InputOf(Player p) => (ScriptedInput)p.Input;

        public static void Place(Player p, int c, int r)
        {
            p.X = c + 0.5f;
            p.Y = r + 0.5f;
        }

        /// <summary>Maçı verilen süre kadar 60 kare/sn ilerletir.</summary>
        public static void Run(Match m, float seconds)
        {
            for (float t = 0; t < seconds; t += Dt) m.Update(Dt);
        }

        /// <summary>Koşul sağlanana kadar (en çok <paramref name="maxSeconds"/>) ilerletir.</summary>
        public static bool RunUntil(Match m, System.Func<bool> done, float maxSeconds)
        {
            for (float t = 0; t < maxSeconds; t += Dt)
            {
                if (done()) return true;
                m.Update(Dt);
            }
            return done();
        }

        public static List<Vector2Int> Cells(params (int c, int r)[] cells)
        {
            var list = new List<Vector2Int>();
            foreach (var (c, r) in cells) list.Add(new Vector2Int(c, r));
            return list;
        }
    }
}
