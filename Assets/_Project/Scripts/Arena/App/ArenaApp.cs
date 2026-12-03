using System.Collections.Generic;
using PatiPatlatma.Arena.AI;
using PatiPatlatma.Arena.Art;
using PatiPatlatma.Arena.Audio;
using PatiPatlatma.Arena.Input;
using PatiPatlatma.Arena.Net;
using PatiPatlatma.Arena.UI;
using PatiPatlatma.Arena.View;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PatiPatlatma.Arena
{
    public enum SeatType { P1, P2, Bot, Off, Net }

    /// <summary>Menüdeki bir koltuk (referans: seats).</summary>
    public sealed class Seat
    {
        public SeatType Type;
        public int Cat, Acc, Diff = 1, NetId = -1;
    }

    /// <summary>
    /// Pati Arena'nın akış denetleyicisi (referans: game.js ekranlar + maç + döngü). Koltukları ve kuralları tutar,
    /// maçı kurar, her karede ilerletir, tur sonunda ekranları açar. Çizim <see cref="BoardView"/>, arayüz
    /// <see cref="ArenaUI"/>, ağ <see cref="NetSession"/> sınıfında.
    /// </summary>
    public sealed class ArenaApp : MonoBehaviour
    {
        public const string SceneName = "Arena";

        [SerializeField] private TMP_FontAsset font;

        public readonly Seat[] Seats =
        {
            new() { Type = SeatType.P1, Cat = 0, Acc = 0 },
            new() { Type = SeatType.Bot, Cat = 1, Acc = 1 },
            new() { Type = SeatType.Bot, Cat = 2, Acc = 2 },
            new() { Type = SeatType.Bot, Cat = 3, Acc = 3 },
        };

        [System.NonSerialized] public MatchRules Rules = new();
        public int ArenaSel;
        public bool Rotate;
        public int Humans = 1;

        public Match Match { get; private set; }
        public bool Paused { get; private set; }
        public BoardView Board { get; private set; }
        public ArenaAudio Sfx { get; private set; }
        public ArenaUI UI { get; private set; }
        public NetSession Net { get; private set; }

        public static Color32 SeatColor(int i) => PixelGrid.Hex(ArenaConst.ColorHex[i % 4]);

        public void Configure(TMP_FontAsset f) => font = f;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            Board = new GameObject("BoardView").AddComponent<BoardView>();
            Sfx = new GameObject("ArenaAudio").AddComponent<ArenaAudio>();
            Net = new NetSession(this);
            UI = new GameObject("ArenaUI").AddComponent<ArenaUI>();
            UI.Init(this, new UIFactory(font));
        }

        private void Start() => UI.Show(ScreenId.Menu);

        private void OnDestroy() => Net?.Shutdown();

        public bool IsGuest => Net.Role == NetRole.Guest;
        public bool IsHost => Net.Role == NetRole.Host;

        public bool IsLocal(Player p) => p.Human != null || (IsGuest && p.NetId == Net.MyId);

        public string RoleOf(Player p)
        {
            if (p.HostLocal) return "ev sahibi";
            if (p.Human != null) return IsHost ? "ev sahibi" : $"{p.Human + 1}. oyuncu";
            if (p.NetId != null) return IsGuest && p.NetId == Net.MyId ? "sen" : "LAN";
            return "";
        }

        public void PlaySound(string s)
        {
            if (IsHost && s != "tick" && Match != null) Net.QueueEvent(s);
            Sfx.Play(s);
        }

        public void SetHumans(int n)
        {
            Humans = n;
            Seats[0].Type = SeatType.P1;
            foreach (var s in Seats) if (s.Type == SeatType.P2) s.Type = SeatType.Bot;
            if (n == 2)
                for (int i = 1; i < Seats.Length; i++)
                    if (Seats[i].Type != SeatType.Net) { Seats[i].Type = SeatType.P2; break; }
        }

        public void QuickMatch(int humans)
        {
            SetHumans(humans);
            foreach (var s in Seats) if (s.Type == SeatType.Off) s.Type = SeatType.Bot;
            ArenaSel = -1;
            Rotate = false;
            StartMatch();
        }

        public void StartMatch()
        {
            PlaySound("tick");
            EndMatch();
            Match = new Match(Rules, ArenaSel, Rotate);
            for (int i = 0; i < Seats.Length; i++)
            {
                var s = Seats[i];
                if (s.Type == SeatType.Off) continue;
                var c = CatArt.Cats[s.Cat];
                var p = new Player(i, s.Cat, s.Acc, c.Name, SeatColor(i))
                {
                    Human = s.Type == SeatType.P1 ? 0 : s.Type == SeatType.P2 ? 1 : null,
                    IsBot = s.Type == SeatType.Bot,
                    NetId = s.Type == SeatType.Net ? s.NetId : null,
                    Diff = s.Diff,
                };
                p.Input = p.Human is { } h ? new KeyboardInput(h) : p.IsBot ? new BotBrain() : Net.InputFor(p);
                Match.Players.Add(p);
            }
            Hook(Match);
            Match.NewRound();
            Net.SendRound();
        }

        /// <summary>Maç nesnesine görünüm ve ses bağlar (misafir de kullanır).</summary>
        public void Hook(Match m)
        {
            Match = m;
            Paused = false;
            m.Sound += PlaySound;
            m.HudChanged += UI.RefreshHud;
            m.RoundOver += OnRoundOver;
            Board.Show(m, IsLocal);
            UI.Show(ScreenId.None);
            UI.RefreshHud();
        }

        public void EndMatch()
        {
            if (Match != null)
            {
                Match.Sound -= PlaySound;
                Match.HudChanged -= UI.RefreshHud;
                Match.RoundOver -= OnRoundOver;
            }
            Match = null;
            Paused = false;
            Board.ShowIdle();
            UI.RefreshHud();
        }

        public void NextRound()
        {
            if (Match == null) return;
            Match.NewRound();
            UI.Show(ScreenId.None);
            Net.SendRound();
        }

        public void Rematch()
        {
            if (Match == null) return;
            Match.Restart();
            UI.Show(ScreenId.None);
            Net.SendRound();
        }

        /// <summary>Menüye dön (ev sahibi lobiye döner, misafire "end" gider).</summary>
        public void BackToMenu()
        {
            if (IsGuest) return;
            EndMatch();
            if (IsHost)
            {
                Net.SendEnd();
                Net.BroadcastLobby();
                UI.Show(ScreenId.Lobby);
                return;
            }
            UI.Show(ScreenId.Menu);
        }

        public void TogglePause()
        {
            if (Match == null || IsGuest) return;
            if (!Paused && (Match.State == MatchState.Play || Match.State == MatchState.Intro))
            {
                Paused = true;
                UI.Show(ScreenId.Pause);
            }
            else if (Paused)
            {
                Paused = false;
                UI.Show(ScreenId.None);
            }
        }

        public void ToggleMute()
        {
            Sfx.Muted = !Sfx.Muted;
            UI.RefreshHud();
        }

        private void OnRoundOver()
        {
            UI.Show(Match.Champion != null ? ScreenId.Match : ScreenId.Round);
            Net.SendOver(Match.Champion != null);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                bool inGame = Match != null && (Match.State is MatchState.Play or MatchState.Intro or MatchState.RoundEnd);
                if ((kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame) && (inGame || Paused)) TogglePause();
                if (kb.mKey.wasPressedThisFrame && !UI.TypingText) ToggleMute();
            }

            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            Net.Poll();
            if (Match != null && !Paused && Match.State != MatchState.Over && !IsGuest) Match.Update(dt);
            if (IsGuest) Net.GuestFrame(dt);
            if (IsHost) Net.HostTick();
        }

        /// <summary>Lobi listesi satırı için koltuk sahibinin açıklaması.</summary>
        public string WhoOf(SeatType t, int diff, bool isMe) => t switch
        {
            SeatType.P1 => "ev sahibi",
            SeatType.P2 => "ev sahibi - 2. oyuncu",
            SeatType.Net => isMe ? "sen" : "LAN misafiri",
            SeatType.Bot => "bot - " + Difficulty.Get(diff).Name,
            _ => "boş koltuk",
        };

        public List<Player> Players => Match?.Players;
    }
}
