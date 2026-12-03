using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace PatiPatlatma.Arena.Net
{
    /// <summary>Gelen satır: bağlantı kimliği ve metin (null = bağlantı koptu).</summary>
    public readonly struct NetLine
    {
        public readonly int From;
        public readonly string Text;
        public NetLine(int from, string text) { From = from; Text = text; }
    }

    /// <summary>Satır tabanlı TCP bağlantısı: okuma ayrı iş parçacığında, satırlar ortak kuyruğa düşer.</summary>
    public sealed class LineConn
    {
        public readonly int Id;
        private readonly TcpClient _tcp;
        private readonly StreamWriter _w;
        private readonly object _lock = new();
        private volatile bool _closed;

        public LineConn(int id, TcpClient tcp, ConcurrentQueue<NetLine> inbox)
        {
            Id = id;
            _tcp = tcp;
            _tcp.NoDelay = true;
            var s = tcp.GetStream();
            _w = new StreamWriter(s, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
            var reader = new StreamReader(s, new UTF8Encoding(false));
            new Thread(() =>
            {
                try
                {
                    string line;
                    while (!_closed && (line = reader.ReadLine()) != null) inbox.Enqueue(new NetLine(Id, line));
                }
                catch (Exception) { /* bağlantı kapandı */ }
                if (!_closed) inbox.Enqueue(new NetLine(Id, null));
                _closed = true;
            }) { IsBackground = true, Name = "PatiNetRead" + id }.Start();
        }

        public bool Closed => _closed;

        public void Send(string line)
        {
            if (_closed) return;
            try { lock (_lock) _w.WriteLine(line); }
            catch (Exception) { Close(); }
        }

        public void Close()
        {
            _closed = true;
            try { _tcp.Close(); } catch (Exception) { /* zaten kapalı */ }
        }
    }

    /// <summary>Ev sahibi dinleyicisi: TcpListener ile misafirleri kabul eder.</summary>
    public sealed class NetHost
    {
        public const int Port = 7777;
        public readonly ConcurrentQueue<NetLine> Inbox = new();
        public readonly ConcurrentQueue<LineConn> Accepted = new();
        public readonly Dictionary<int, LineConn> Clients = new();
        private TcpListener _listener;
        private int _nextId = 1;

        public bool Start(out string error)
        {
            error = null;
            try
            {
                _listener = new TcpListener(IPAddress.Any, Port);
                _listener.Start();
            }
            catch (Exception e)
            {
                error = e.Message;
                return false;
            }

            new Thread(() =>
            {
                try
                {
                    while (true)
                    {
                        var c = _listener.AcceptTcpClient();
                        Accepted.Enqueue(new LineConn(Interlocked.Increment(ref _nextId) - 1, c, Inbox));
                    }
                }
                catch (Exception) { /* dinleyici durdu */ }
            }) { IsBackground = true, Name = "PatiNetAccept" }.Start();
            return true;
        }

        public void Send(int id, string line)
        {
            if (Clients.TryGetValue(id, out var c)) c.Send(line);
        }

        public void SendAll(string line)
        {
            foreach (var c in Clients.Values) c.Send(line);
        }

        public void Stop()
        {
            try { _listener?.Stop(); } catch (Exception) { /* yok say */ }
            foreach (var c in Clients.Values) c.Close();
            Clients.Clear();
        }

        /// <summary>Bu bilgisayarın yerel IPv4 adresleri (lobide gösterilir).</summary>
        public static List<string> LocalIps()
        {
            var list = new List<string>();
            try
            {
                foreach (var a in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
                    if (a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)) list.Add(a.ToString());
            }
            catch (Exception) { /* ağ yok */ }
            return list;
        }
    }

    /// <summary>Misafir bağlantısı: arka planda bağlanır, sonra satır alıp verir.</summary>
    public sealed class NetClient
    {
        public readonly ConcurrentQueue<NetLine> Inbox = new();
        private LineConn _conn;
        private volatile int _state; // 0 bağlanıyor, 1 bağlı, -1 hata

        public int State => _state;

        public void Connect(string host, int port)
        {
            new Thread(() =>
            {
                try
                {
                    var tcp = new TcpClient();
                    var ar = tcp.BeginConnect(host, port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(4000)) throw new TimeoutException();
                    tcp.EndConnect(ar);
                    _conn = new LineConn(0, tcp, Inbox);
                    _state = 1;
                }
                catch (Exception) { _state = -1; }
            }) { IsBackground = true, Name = "PatiNetConnect" }.Start();
        }

        public void Send(string line) => _conn?.Send(line);
        public void Close() => _conn?.Close();
    }
}
