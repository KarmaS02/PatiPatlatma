using System;

namespace PatiPatlatma.Arena.Net
{
    /// <summary>
    /// LAN iletileri (referans: server.py + NET.on). Her ileti tek satır JSON; önce <see cref="MsgHead"/> ile türü
    /// ("t") okunur, sonra ilgili sınıfa çözülür. Ev sahibi oyunu yönetir, misafir yalnızca tuş yollar ve çizer.
    /// </summary>
    [Serializable] public class MsgHead { public string t; }

    /// <summary>Bağlanınca ev sahibinden: misafirin kimliği.</summary>
    [Serializable] public class HelloMsg { public string t = "hello"; public int id; public bool host = true; public int port; }

    /// <summary>Ev sahibinin kendi kaydı (sunucu sürümündeki "hosted"; uygulama içinde yerel olarak kullanılır).</summary>
    [Serializable] public class HostedMsg { public string t = "hosted"; }

    /// <summary>Misafir: odaya otur / kedi ve süs değiştir.</summary>
    [Serializable] public class JoinMsg { public string t = "join"; public int cat; public int acc; }

    [Serializable] public class SimpleMsg
    {
        public string t;
        public SimpleMsg() { }
        public SimpleMsg(string type) => t = type;
    }

    /// <summary>Misafir tuşları: yön ve toplam yumak basışı (bc artınca yeni yumak).</summary>
    [Serializable] public class InMsg { public string t = "in"; public int dx, dy, bc; }

    [Serializable] public class LobbySeat { public int i; public string type; public int cat, acc, diff, net = -1; }

    [Serializable] public class LobbyMsg { public string t = "lobby"; public LobbySeat[] list; }

    [Serializable] public class RulesDto { public int time, hp, wins; }

    [Serializable] public class RoundPlayer
    {
        public int id, cat, acc, diff, net = -1, h, score;
        public string name, color;
        public bool bot;
    }

    /// <summary>Tur başı: arena, harita (g: hücre, sp: özel zemin, bv: kutu deseni), kurallar, kediler.</summary>
    [Serializable] public class RoundMsg
    {
        public string t = "r";
        public string a, g, sp, bv;
        public int n;
        public RulesDto ru;
        public RoundPlayer[] pl;
    }

    [Serializable] public class PState
    {
        public int id, dir, hp, maxBombs, range, score;
        public float x, y, walk, dead, inv, speed;
        public bool moving, shield, alive, kick;
        public string curse;
    }

    [Serializable] public class BState { public int c, r, o, sx, sy; public float t, mv; }

    [Serializable] public class FState { public int c, r; public float t; public string o; }

    [Serializable] public class UState { public int c, r; public string icon; public bool bad; }

    /// <summary>Saniyede 20 kez ev sahibinden: tüm oyun durumu ve bu aralıktaki ses olayları.</summary>
    [Serializable] public class StateMsg
    {
        public string t = "s";
        public string st, g;
        public float it, rt;
        public PState[] p;
        public BState[] b;
        public FState[] f;
        public UState[] u;
        public string[] ev;
    }

    [Serializable] public class OverRow { public string[] c; }

    /// <summary>Tur ya da maç sonu: k "round"/"match", w kazanan kimliği, başlık, satırlar, sıradaki oda.</summary>
    [Serializable] public class OverMsg
    {
        public string t = "over";
        public string k, title, next;
        public int w = -1;
        public OverRow[] rows;
    }
}
