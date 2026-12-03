using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace PatiPatlatma.Arena.Net
{
    /// <summary>Aynı ağda bulunan oda.</summary>
    public sealed class RoomInfo
    {
        public string Name, Ip;
        public int Port;
        public double LastSeen;
    }

    /// <summary>
    /// "Aynı ağ" oda keşfi: ev sahibi her saniye UDP 7778'e "PATI_ARENA|ad|port" yayınlar; misafir aynı portu
    /// dinleyip son 3 sn içinde duyulan odaları listeler.
    /// </summary>
    public sealed class NetDiscovery
    {
        public const int Port = 7778;
        private const string Tag = "PATI_ARENA";

        private readonly Dictionary<string, RoomInfo> _rooms = new();
        private readonly object _lock = new();
        private UdpClient _listen, _send;
        private Thread _thread;
        private double _nextBeacon;

        public static double Now => DateTime.UtcNow.Subtract(DateTime.UnixEpoch).TotalSeconds;

        // ---- Misafir: dinle ----

        public void StartListening()
        {
            if (_listen != null) return;
            try
            {
                _listen = new UdpClient();
                _listen.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                _listen.Client.Bind(new IPEndPoint(IPAddress.Any, Port));
            }
            catch (Exception)
            {
                _listen = null;
                return;
            }

            var sock = _listen;
            _thread = new Thread(() =>
            {
                var ep = new IPEndPoint(IPAddress.Any, 0);
                try
                {
                    while (true)
                    {
                        var data = sock.Receive(ref ep);
                        var parts = Encoding.UTF8.GetString(data).Split('|');
                        if (parts.Length < 3 || parts[0] != Tag || !int.TryParse(parts[2], out int port)) continue;
                        lock (_lock)
                            _rooms[ep.Address + ":" + port] = new RoomInfo { Name = parts[1], Ip = ep.Address.ToString(), Port = port, LastSeen = Now };
                    }
                }
                catch (Exception) { /* soket kapandı */ }
            }) { IsBackground = true, Name = "PatiDiscovery" };
            _thread.Start();
        }

        public void StopListening()
        {
            try { _listen?.Close(); } catch (Exception) { /* yok say */ }
            _listen = null;
            lock (_lock) _rooms.Clear();
        }

        public List<RoomInfo> Rooms()
        {
            var list = new List<RoomInfo>();
            double now = Now;
            lock (_lock)
                foreach (var r in _rooms.Values)
                    if (now - r.LastSeen < 3) list.Add(r);
            list.Sort((a, b) => string.CompareOrdinal(a.Ip, b.Ip));
            return list;
        }

        // ---- Ev sahibi: yayınla ----

        /// <summary>Her karede çağrılır; saniyede bir yayın yapar.</summary>
        public void Beacon(string name, int tcpPort)
        {
            double now = Now;
            if (now < _nextBeacon) return;
            _nextBeacon = now + 1;
            try
            {
                _send ??= new UdpClient { EnableBroadcast = true };
                var data = Encoding.UTF8.GetBytes($"{Tag}|{name.Replace("|", "")}|{tcpPort}");
                _send.Send(data, data.Length, new IPEndPoint(IPAddress.Broadcast, Port));
            }
            catch (Exception) { /* ağ yok; sonraki saniye yeniden dener */ }
        }

        public void StopBeacon()
        {
            try { _send?.Close(); } catch (Exception) { /* yok say */ }
            _send = null;
        }
    }
}
