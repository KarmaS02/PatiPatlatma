using System;
using System.Collections.Generic;
using UnityEngine;

namespace PatiPatlatma.Arena
{
    public enum MatchState { Intro, Play, RoundEnd, Over }

    /// <summary>
    /// Bir maçın kuralları (soyutlama örneği): turlar, geri sayım, ani ölüm, kazanan ve skor. Unity nesnesi bilmez;
    /// görünüm her karede durumu okur. Ev sahibinde <see cref="Update"/> çalışır, misafirde durum ağdan yazılır.
    /// Dosyalar: Match (akış), Match.Physics (hareket, yumak), ExplosionSystem (patlama ve zincir).
    /// </summary>
    public sealed partial class Match
    {
        public readonly List<Player> Players = new();
        public readonly List<Bomb> Bombs = new();
        public readonly List<Flame> Flames = new();
        public readonly List<PowerUp> PowerUps = new();
        public readonly MatchRules Rules;
        public readonly ExplosionSystem Explosions;

        public Board Board { get; private set; }
        public ArenaDef Arena => Board?.Def;
        public MatchState State { get; set; } = MatchState.Intro;
        public float RoundT, IntroT, EndT;
        public int RoundNo;
        public Player Winner { get; private set; }
        public Player Champion { get; private set; }
        public readonly List<Vector2Int> Spiral = new();

        /// <summary>-1 rastgele; aksi halde arena sırası.</summary>
        public int ArenaSel;
        public bool Rotate;

        private float _sdT;

        /// <summary>Ses olayı ("place", "boom", "pick", "hit", "kick", "tp", "curse", "win", "tick").</summary>
        public event Action<string> Sound;
        /// <summary>Künyelerde görünen bir değer değişti.</summary>
        public event Action HudChanged;
        /// <summary>Tur bitti (Over durumuna geçildi). Champion doluysa maç bitti.</summary>
        public event Action RoundOver;

        public Match(MatchRules rules, int arenaSel, bool rotate)
        {
            Rules = rules;
            ArenaSel = arenaSel;
            Rotate = rotate;
            Explosions = new ExplosionSystem(this);
        }

        public void PlaySound(string s) => Sound?.Invoke(s);
        public void NotifyHud() => HudChanged?.Invoke();

        public ArenaDef NextArenaPreview()
        {
            if (ArenaSel == -1) return null;
            return Rotate ? ArenaDefs.All[(ArenaSel + RoundNo) % ArenaDefs.All.Length] : Arena;
        }

        private ArenaDef ChooseArena()
        {
            if (ArenaSel == -1) return Rng.Pick(ArenaDefs.All);
            if (Rotate) return ArenaDefs.All[(ArenaSel + RoundNo - 1) % ArenaDefs.All.Length];
            return ArenaDefs.All[ArenaSel];
        }

        /// <summary>Yeni tur: arena seç, haritayı kur, kedileri köşelere koy, 2.4 sn geri sayım.</summary>
        public void NewRound()
        {
            RoundNo++;
            Board = Board.Generate(ChooseArena());
            Bombs.Clear(); Flames.Clear(); PowerUps.Clear();
            RoundT = 0; _sdT = 0; Winner = null; Champion = null;
            MakeSpiral();
            for (int i = 0; i < Players.Count; i++) Players[i].ResetForRound(ArenaConst.Spawn[i % 4], Rules.Hp);
            State = MatchState.Intro;
            IntroT = 2.4f;
            NotifyHud();
        }

        /// <summary>Maç sonunda "Tekrar oyna".</summary>
        public void Restart()
        {
            foreach (var p in Players) p.ResetMatchStats();
            RoundNo = 0;
            NewRound();
        }

        /// <summary>Misafir: ev sahibinin gönderdiği haritayla turu kurar (kural çalıştırmaz).</summary>
        public void SetRemoteRound(Board board, int roundNo)
        {
            Board = board;
            RoundNo = roundNo;
            Bombs.Clear(); Flames.Clear(); PowerUps.Clear();
            Winner = null; Champion = null;
            State = MatchState.Intro;
            IntroT = 2.4f;
        }

        public void SetRemoteOutcome(Player winner, Player champion)
        {
            Winner = winner;
            Champion = champion;
            State = MatchState.Over;
        }

        private void MakeSpiral()
        {
            Spiral.Clear();
            int t = 1, b = ArenaConst.H - 2, l = 1, r = ArenaConst.W - 2;
            var outList = new List<Vector2Int>();
            while (t <= b && l <= r)
            {
                for (int c = l; c <= r; c++) outList.Add(new Vector2Int(c, t));
                for (int y = t + 1; y <= b; y++) outList.Add(new Vector2Int(r, y));
                if (t < b) for (int c = r - 1; c >= l; c--) outList.Add(new Vector2Int(c, b));
                if (l < r) for (int y = b - 1; y > t; y--) outList.Add(new Vector2Int(l, y));
                t++; b--; l++; r--;
            }

            foreach (var v in outList) if (Board.Cell(v) != 1) Spiral.Add(v);
        }

        /// <summary>Tur süresi dolunca dıştan içe her 0.2 sn bir hücre duvara döner; içindeki kedi elenir.</summary>
        private void SuddenDeath(float dt)
        {
            if (RoundT < Rules.Time || Spiral.Count == 0) return;
            _sdT -= dt;
            if (_sdT > 0) return;
            _sdT = 0.2f;
            var v = Spiral[0];
            Spiral.RemoveAt(0);
            Board.Petrify(v.x, v.y);
            Bombs.RemoveAll(b => b.C == v.x && b.R == v.y);
            PowerUps.RemoveAll(u => u.C == v.x && u.R == v.y);
            foreach (var p in Players)
                if (p.Alive && p.Overlaps(v.x, v.y))
                {
                    p.Crush();
                    NotifyHud();
                }
        }

        /// <summary>Bir simülasyon adımı (referans: update).</summary>
        public void Update(float dt)
        {
            if (State == MatchState.Over) return;
            if (State == MatchState.Intro)
            {
                int before = Mathf.CeilToInt(IntroT);
                IntroT -= dt;
                if (Mathf.CeilToInt(IntroT) != before && IntroT > 0) PlaySound("tick");
                if (IntroT <= 0) State = MatchState.Play;
                return;
            }

            if (State == MatchState.Play)
            {
                RoundT += dt;
                SuddenDeath(dt);
            }

            if (State == MatchState.RoundEnd)
            {
                EndT -= dt;
                if (EndT <= 0) { FinishRound(); return; }
            }

            foreach (var b in Bombs) b.T -= dt;
            MoveBombs(dt);
            foreach (var b in Bombs.FindAll(b => b.T <= 0)) Explosions.Explode(b);

            foreach (var f in Flames) f.T -= dt;
            Flames.RemoveAll(f => f.T <= 0);
            foreach (var u in PowerUps) u.Wait -= dt;

            bool changed = false;
            foreach (var p in Players) changed |= UpdatePlayer(p, dt);
            if (changed) NotifyHud();

            if (State == MatchState.Play)
            {
                Player last = null;
                int alive = 0;
                foreach (var p in Players) if (p.Alive) { alive++; last = p; }
                if (alive <= 1)
                {
                    State = MatchState.RoundEnd;
                    EndT = 1.4f;
                    if (last != null) last.Score++;
                    NotifyHud();
                }
            }
        }

        private void FinishRound()
        {
            State = MatchState.Over;
            Player firstAlive = null;
            foreach (var p in Players)
            {
                if (firstAlive == null && p.Alive) firstAlive = p;
                if (Champion == null && p.Score >= Rules.Wins) Champion = p;
            }

            Winner = Champion ?? firstAlive;
            PlaySound("win");
            RoundOver?.Invoke();
        }
    }
}
