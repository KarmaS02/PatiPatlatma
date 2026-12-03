using System.Collections.Generic;
using PatiPatlatma.Arena.Art;
using PatiPatlatma.Arena.Input;
using PatiPatlatma.Arena.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PatiPatlatma.Arena.Net
{
    /// <summary>Misafir tarafı (referans: NET.on misafir dalı, NET.frame, NET.sendIn).</summary>
    public sealed partial class NetSession
    {
        private NetClient _client;
        private bool _fresh, _joined;
        private string _gstr = "", _sig = "", _lastIn = "";
        private float _lastInT;
        private int _bc;
        private readonly List<int> _order0 = new(), _order1 = new();

        /// <summary>Misafirin seçtiği kedi ve süs (referans: NET.me).</summary>
        public int MyCat = 5, MyAcc;
        public LobbySeat[] GuestLobby = new LobbySeat[0];
        public bool Connecting => Role == NetRole.Guest && _client != null && _client.State == 0;

        public void Join(string ip)
        {
            Close(false);
            Message = "";
            ip = string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip.Trim();
            int port = NetHost.Port;
            int colon = ip.LastIndexOf(':');
            if (colon > 0 && int.TryParse(ip[(colon + 1)..], out int p)) { port = p; ip = ip[..colon]; }
            Role = NetRole.Guest;
            _joined = false;
            _client = new NetClient();
            _client.Connect(ip, port);
            _app.UI.RefreshScreen(ScreenId.Lan);
        }

        private void SendGuest(object o) => _client?.Send(ToJson(o));

        public void SendJoin() => SendGuest(new JoinMsg { cat = MyCat, acc = MyAcc });

        private void CloseGuest()
        {
            if (_client == null) return;
            SendGuest(new SimpleMsg("leave"));
            _client.Close();
            _client = null;
        }

        private void PollGuest()
        {
            if (_client == null) return;
            if (_client.State == -1) { Fail("Ev sahibine bağlanılamadı. Adresi ve aynı ağda olduğunuzu kontrol edin."); return; }
            while (_client != null && _client.Inbox.TryDequeue(out var line))
            {
                if (line.Text == null) { Fail(_joined ? "Ev sahibiyle bağlantı koptu." : "Ev sahibine bağlanılamadı."); return; }
                HandleGuest(line.Text);
            }
        }

        private void HandleGuest(string text)
        {
            var head = JsonUtility.FromJson<MsgHead>(text);
            switch (head?.t)
            {
                case "hello":
                    MyId = JsonUtility.FromJson<HelloMsg>(text).id;
                    SendJoin();
                    break;
                case "joined":
                    _joined = true;
                    if (_app.Match == null) _app.UI.Show(ScreenId.Wait);
                    break;
                case "full": Fail("Oda dolu. Ev sahibi bir koltuğu boşaltmalı."); break;
                case "busy": Fail("Maç devam ediyor. Ev sahibi menüye dönünce tekrar katıl."); break;
                case "hostgone": Fail("Ev sahibi odayı kapattı."); break;
                case "lobby":
                    GuestLobby = JsonUtility.FromJson<LobbyMsg>(text).list ?? new LobbySeat[0];
                    _app.UI.RefreshScreen(ScreenId.Wait);
                    break;
                case "r": OnRound(JsonUtility.FromJson<RoundMsg>(text)); break;
                case "s": OnState(JsonUtility.FromJson<StateMsg>(text)); break;
                case "over": OnOver(JsonUtility.FromJson<OverMsg>(text)); break;
                case "end":
                    _app.EndMatch();
                    _app.UI.Show(ScreenId.Wait);
                    break;
            }
        }

        private void OnRound(RoundMsg r)
        {
            var rules = new MatchRules { Time = r.ru.time, Hp = r.ru.hp, Wins = r.ru.wins };
            var m = new Match(rules, -1, false);
            foreach (var o in r.pl)
            {
                var p = new Player(o.id, o.cat, o.acc, o.name, PixelGrid.Hex(o.color))
                {
                    IsBot = o.bot, Diff = o.diff, NetId = o.net >= 0 ? o.net : null, HostLocal = o.h == 1, Score = o.score,
                };
                p.ResetForRound(ArenaConst.Spawn[m.Players.Count % 4], rules.Hp);
                m.Players.Add(p);
            }
            m.SetRemoteRound(Board.Decode(ArenaDefs.ById(r.a), r.g, r.sp, r.bv), r.n);
            _gstr = r.g;
            _fresh = true;
            _sig = "";
            _app.EndMatch();
            _app.Hook(m);
        }

        private void OnState(StateMsg s)
        {
            var m = _app.Match;
            if (m == null) return;
            bool pause = s.st == "pause";
            if (!pause) m.State = s.st switch { "intro" => MatchState.Intro, "play" => MatchState.Play, "roundEnd" => MatchState.RoundEnd, _ => MatchState.Over };
            m.IntroT = s.it;
            m.RoundT = s.rt;
            if (s.g != _gstr) { _gstr = s.g; m.Board.ApplyCells(s.g); }

            foreach (var a in s.p)
            {
                var p = m.Players.Find(q => q.Id == a.id);
                if (p == null) continue;
                p.NetX = a.x; p.NetY = a.y;
                if (_fresh || Mathf.Abs(p.X - a.x) + Mathf.Abs(p.Y - a.y) > 1.5f) { p.X = a.x; p.Y = a.y; }
                p.Dir = (Facing)Mathf.Clamp(a.dir, 0, 3);
                p.Walk = a.walk;
                p.Moving = a.moving;
                CurseType? cu = System.Enum.TryParse<CurseType>(a.curse, out var ct) ? ct : null;
                p.ApplyNetState(a.hp, a.shield, a.alive, a.dead, a.inv, cu, a.kick, a.maxBombs, a.range, a.speed, a.score);
            }
            _fresh = false;

            m.Bombs.Clear();
            foreach (var b in s.b)
            {
                var owner = m.Players.Find(q => q.Id == b.o);
                var bomb = new Bomb(b.c, b.r, owner, 0, b.t) { Mv = b.mv };
                if (b.sx != 0 || b.sy != 0) bomb.Slide = new Vector2Int(b.sx, b.sy);
                m.Bombs.Add(bomb);
            }
            m.Flames.Clear();
            foreach (var f in s.f) m.Flames.Add(new Flame { C = f.c, R = f.r, T = f.t, Kind = string.IsNullOrEmpty(f.o) ? 'm' : f.o[0] });
            m.PowerUps.Clear();
            foreach (var u in s.u) m.PowerUps.Add(new RemotePowerUp(u.c, u.r, u.icon, u.bad));
            if (s.ev != null) foreach (var e in s.ev) _app.Sfx.Play(e);

            var sig = new System.Text.StringBuilder();
            foreach (var p in m.Players)
                sig.Append(p.Hp).Append(p.Shield).Append(p.Alive).Append(p.Curse).Append(p.CanKick).Append(p.MaxBombs).Append(p.Range).Append(p.Speed).Append(p.Score).Append('|');
            if (sig.ToString() != _sig) { _sig = sig.ToString(); _app.UI.RefreshHud(); }

            if (pause && _app.UI.Current != ScreenId.Pause) _app.UI.Show(ScreenId.Pause);
            if (!pause && _app.UI.Current == ScreenId.Pause) _app.UI.Show(ScreenId.None);
        }

        private void OnOver(OverMsg o)
        {
            if (_app.Match == null) return;
            var info = new OverInfo { IsMatch = o.k == "match", WinnerId = o.w, Title = o.title ?? "", Next = o.next ?? "" };
            if (o.rows != null) foreach (var r in o.rows) info.Rows.Add(r.c);
            _app.Match.State = MatchState.Over;
            var id = info.IsMatch ? ScreenId.Match : ScreenId.Round;
            _app.UI.Get<ResultScreen>(id).Info = info;
            _app.UI.Show(id);
        }

        /// <summary>Misafir karesi: konumları yumuşat, tuşları yolla (referans: NET.frame + sendIn).</summary>
        public void GuestFrame(float dt)
        {
            var m = _app.Match;
            if (m == null || _client == null) return;
            float k = Mathf.Min(1, dt * 18);
            foreach (var p in m.Players) { p.X += (p.NetX - p.X) * k; p.Y += (p.NetY - p.Y) * k; }

            var kb = Keyboard.current;
            bool tap = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            if (tap) _bc++;
            var (dx, dy) = KeyboardInput.ReadDir(0, _order0);
            var (ax, ay) = KeyboardInput.ReadDir(1, _order1);
            if (dx == 0 && dy == 0) { dx = ax; dy = ay; }
            if (m.State != MatchState.Play && !tap) return;
            string sig = $"{dx},{dy},{_bc}";
            if (tap || sig != _lastIn || Time.unscaledTime - _lastInT > .2f)
            {
                _lastIn = sig;
                _lastInT = Time.unscaledTime;
                SendGuest(new InMsg { dx = dx, dy = dy, bc = _bc });
            }
        }
    }
}
