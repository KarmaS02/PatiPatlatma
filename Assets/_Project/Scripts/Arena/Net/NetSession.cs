using System.Collections.Generic;
using PatiPatlatma.Arena.AI;
using PatiPatlatma.Arena.Art;
using PatiPatlatma.Arena.UI;
using UnityEngine;

namespace PatiPatlatma.Arena.Net
{
    public enum NetRole { None, Host, Guest }

    /// <summary>Misafirin tuşlarını ev sahibindeki kediye çeviren girdi kaynağı (referans: netInput).</summary>
    public sealed class NetInput : IInputSource
    {
        public int Dx, Dy, Bc, Seen;

        public InputFrame Read(Player self, Match match, float dt)
        {
            bool bomb = Bc > Seen;
            Seen = Bc;
            return new InputFrame { Dx = Mathf.Clamp(Dx, -1, 1), Dy = Mathf.Clamp(Dy, -1, 1), Bomb = bomb };
        }
    }

    /// <summary>
    /// LAN oturumu (referans: NET). Ev sahibi uygulama içinde TCP 7777'de oda açar, oyunu yönetir ve 20 Hz durum
    /// yollar; misafir tuş yollar, gelen durumu yumuşatarak çizer. Oda keşfi UDP 7778 yayınıyla.
    /// Bu dosya: ortak kısım + ev sahibi. Misafir: NetSession.Guest.cs.
    /// </summary>
    public sealed partial class NetSession
    {
        private readonly ArenaApp _app;
        private NetHost _host;
        private readonly Dictionary<int, NetInput> _inputs = new();
        private readonly List<string> _events = new();
        private float _lastTick;

        public readonly NetDiscovery Discovery = new();
        public NetRole Role { get; private set; }
        public int MyId { get; private set; } = -1;
        public string Message = "";
        public List<string> Ips { get; private set; } = new();

        public NetSession(ArenaApp app) => _app = app;

        public static string ToJson(object o) => JsonUtility.ToJson(o);

        public IInputSource InputFor(Player p)
        {
            int id = p.NetId ?? -1;
            if (!_inputs.TryGetValue(id, out var inp)) _inputs[id] = inp = new NetInput();
            inp.Seen = inp.Bc;
            return inp;
        }

        public void QueueEvent(string s) => _events.Add(s);

        // ---------- Ev sahibi ----------

        public void Host()
        {
            Close(false);
            _host = new NetHost();
            if (!_host.Start(out string err))
            {
                _host = null;
                Fail("Oda kurulamadı: port 7777 kullanımda olabilir. (" + err + ")");
                return;
            }
            Role = NetRole.Host;
            Ips = NetHost.LocalIps();
            foreach (var s in _app.Seats) if (s.Type == SeatType.Net) { s.Type = SeatType.Bot; s.NetId = -1; }
            HandleHost(new NetLine(0, ToJson(new HostedMsg())));
        }

        public string RoomName => CatArt.Cats[_app.Seats[0].Cat].Name + " evi";

        private void HandleHost(NetLine line)
        {
            if (line.Text == null) { Leave(line.From); return; }
            var head = JsonUtility.FromJson<MsgHead>(line.Text);
            switch (head?.t)
            {
                case "hosted":
                    BroadcastLobby();
                    _app.UI.Show(ScreenId.Lobby);
                    break;
                case "join":
                    Join(line.From, JsonUtility.FromJson<JoinMsg>(line.Text));
                    break;
                case "in":
                    var m = JsonUtility.FromJson<InMsg>(line.Text);
                    if (!_inputs.TryGetValue(line.From, out var inp)) _inputs[line.From] = inp = new NetInput();
                    inp.Dx = m.dx; inp.Dy = m.dy; inp.Bc = m.bc;
                    break;
                case "leave":
                    Leave(line.From);
                    break;
            }
        }

        private void Join(int id, JoinMsg m)
        {
            Seat seat = null;
            foreach (var s in _app.Seats) if (s.Type == SeatType.Net && s.NetId == id) seat = s;
            if (seat == null)
            {
                if (_app.Match != null) { _host.Send(id, ToJson(new SimpleMsg("busy"))); return; }
                foreach (int i in new[] { 3, 2, 1 })
                    if (_app.Seats[i].Type is SeatType.Bot or SeatType.Off) { seat = _app.Seats[i]; break; }
                if (seat == null) { _host.Send(id, ToJson(new SimpleMsg("full"))); return; }
                seat.Type = SeatType.Net;
                seat.NetId = id;
            }
            seat.Cat = Mathf.Clamp(m.cat, 0, CatArt.Cats.Length - 1);
            seat.Acc = Mathf.Clamp(m.acc, 0, CatArt.AccCount - 1);
            _host.Send(id, ToJson(new SimpleMsg("joined")));
            BroadcastLobby();
            _app.UI.RefreshScreen(ScreenId.Cats);
            _app.PlaySound("tick");
        }

        /// <summary>Misafir ayrıldı / koptu: koltuğu bota, maçtaki kedisi Normal bota döner.</summary>
        private void Leave(int id)
        {
            if (_host != null && _host.Clients.TryGetValue(id, out var c)) { c.Close(); _host.Clients.Remove(id); }
            foreach (var s in _app.Seats) if (s.Type == SeatType.Net && s.NetId == id) { s.Type = SeatType.Bot; s.NetId = -1; }
            if (_app.Match != null)
                foreach (var p in _app.Match.Players)
                    if (p.NetId == id) { p.NetId = null; p.IsBot = true; p.Diff = 1; p.Input = new BotBrain(); }
            BroadcastLobby();
            _app.UI.RefreshScreen(ScreenId.Cats);
            _app.UI.RefreshHud();
        }

        public LobbySeat[] LobbyList()
        {
            var list = new LobbySeat[_app.Seats.Length];
            for (int i = 0; i < list.Length; i++)
            {
                var s = _app.Seats[i];
                list[i] = new LobbySeat { i = i, type = s.Type.ToString().ToLowerInvariant(), cat = s.Cat, acc = s.Acc, diff = s.Diff, net = s.NetId };
            }
            return list;
        }

        public void BroadcastLobby()
        {
            if (Role != NetRole.Host) return;
            _host.SendAll(ToJson(new LobbyMsg { list = LobbyList() }));
            _app.UI.RefreshScreen(ScreenId.Lobby);
        }

        public void SendRound()
        {
            if (Role != NetRole.Host || _app.Match == null) return;
            _events.Clear();
            var m = _app.Match;
            var pl = new List<RoundPlayer>();
            foreach (var p in m.Players)
                pl.Add(new RoundPlayer
                {
                    id = p.Id, name = p.Name, cat = p.CatIndex, acc = p.AccIndex, color = ColorUtility.ToHtmlStringRGB(p.Color),
                    bot = p.IsBot, diff = p.Diff, net = p.NetId ?? -1, h = p.Human != null ? 1 : 0, score = p.Score,
                });
            _host.SendAll(ToJson(new RoundMsg
            {
                a = m.Arena.Id, n = m.RoundNo, ru = new RulesDto { time = m.Rules.Time, hp = m.Rules.Hp, wins = m.Rules.Wins },
                g = m.Board.EncodeCells(), sp = m.Board.EncodeSpecials(), bv = m.Board.EncodeVariants(), pl = pl.ToArray(),
            }));
        }

        /// <summary>20 Hz durum yayını ve oda keşif yayını.</summary>
        public void HostTick()
        {
            Discovery.Beacon(RoomName, NetHost.Port);
            var m = _app.Match;
            if (m == null || m.Board == null || Time.unscaledTime - _lastTick < .05f) return;
            _lastTick = Time.unscaledTime;
            var msg = new StateMsg
            {
                st = _app.Paused ? "pause" : StateName(m.State), it = m.IntroT, rt = m.RoundT, g = m.Board.EncodeCells(),
                p = new PState[m.Players.Count], b = new BState[m.Bombs.Count], ev = _events.ToArray(),
            };
            _events.Clear();
            for (int i = 0; i < m.Players.Count; i++)
            {
                var p = m.Players[i];
                msg.p[i] = new PState
                {
                    id = p.Id, x = p.X, y = p.Y, dir = (int)p.Dir, walk = p.Walk, moving = p.Moving, hp = p.Hp, shield = p.Shield,
                    alive = p.Alive, dead = p.Dead, inv = p.Inv, curse = p.Curse?.ToString() ?? "", kick = p.CanKick,
                    maxBombs = p.MaxBombs, range = p.Range, speed = p.Speed, score = p.Score,
                };
            }
            for (int i = 0; i < m.Bombs.Count; i++)
            {
                var b = m.Bombs[i];
                msg.b[i] = new BState { c = b.C, r = b.R, t = b.T, o = b.Owner.Id, mv = b.Mv, sx = b.Slide?.x ?? 0, sy = b.Slide?.y ?? 0 };
            }
            var fl = new List<FState>();
            foreach (var f in m.Flames) fl.Add(new FState { c = f.C, r = f.R, t = f.T, o = f.Kind.ToString() });
            msg.f = fl.ToArray();
            var us = new List<UState>();
            foreach (var u in m.PowerUps) if (u.Wait <= 0) us.Add(new UState { c = u.C, r = u.R, icon = u.Icon, bad = u.Bad });
            msg.u = us.ToArray();
            _host.SendAll(ToJson(msg));
        }

        public static string StateName(MatchState s) => s switch
        {
            MatchState.Intro => "intro", MatchState.Play => "play", MatchState.RoundEnd => "roundEnd", _ => "over",
        };

        public void SendOver(bool isMatch)
        {
            if (Role != NetRole.Host) return;
            var o = OverInfo.Build(_app.Match);
            var rows = new OverRow[o.Rows.Count];
            for (int i = 0; i < rows.Length; i++) rows[i] = new OverRow { c = o.Rows[i] };
            _host.SendAll(ToJson(new OverMsg { k = isMatch ? "match" : "round", w = o.WinnerId, title = o.Title, next = o.Next, rows = rows }));
        }

        public void SendEnd()
        {
            if (Role == NetRole.Host) _host.SendAll(ToJson(new SimpleMsg("end")));
        }

        /// <summary>Her karede: kabul edilen bağlantıları ve gelen satırları ana iş parçacığında işler.</summary>
        public void Poll()
        {
            if (_host != null)
            {
                while (_host.Accepted.TryDequeue(out var c))
                {
                    _host.Clients[c.Id] = c;
                    c.Send(ToJson(new HelloMsg { id = c.Id, port = NetHost.Port }));
                }
                while (_host.Inbox.TryDequeue(out var line)) HandleHost(line);
            }
            PollGuest();
        }

        /// <summary>Odayı kapat / odadan ayrıl (referans: NET.close).</summary>
        public void Close(bool showScreen = true)
        {
            var was = Role;
            if (_host != null)
            {
                _host.SendAll(ToJson(new SimpleMsg("hostgone")));
                _host.Stop();
                _host = null;
            }
            Discovery.StopBeacon();
            CloseGuest();
            Role = NetRole.None;
            _inputs.Clear();
            foreach (var s in _app.Seats) if (s.Type == SeatType.Net) { s.Type = SeatType.Bot; s.NetId = -1; }
            if (!showScreen) return;
            _app.EndMatch();
            _app.UI.Show(was == NetRole.Guest ? ScreenId.Lan : ScreenId.Menu);
        }

        private void Fail(string msg)
        {
            Close(false);
            Message = msg;
            _app.EndMatch();
            _app.UI.Show(ScreenId.Lan);
        }

        public void Shutdown()
        {
            Close(false);
            Discovery.StopListening();
        }
    }
}
