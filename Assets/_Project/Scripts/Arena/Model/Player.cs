using System.Collections.Generic;
using UnityEngine;

namespace PatiPatlatma.Arena
{
    public enum Facing { Down, Up, Left, Right }

    public enum CurseType { Ters, Yavas, Yasak, Otomatik }

    /// <summary>Maç sonu tablosu için istatistik.</summary>
    public sealed class PlayerStats
    {
        public int Kills, Boxes, Picks, Deaths;
    }

    /// <summary>
    /// Arenadaki kedi (kapsülleme örneği): can, kalkan ve güçler yalnızca <see cref="TakeHit"/>, <see cref="Heal"/>,
    /// <see cref="GiveShield"/> gibi kurallı metotlarla değişir. Kalkan birikmez, can en çok kural canı kadardır.
    /// Girdi <see cref="IInputSource"/>'tan gelir: klavye, bot ya da ağ — kedi hangisi olduğunu bilmez.
    /// </summary>
    public sealed class Player
    {
        public readonly int Id;          // koltuk sırası (renk ve doğma köşesi)
        public readonly int CatIndex, AccIndex;
        public readonly string Name;
        public readonly Color32 Color;

        public IInputSource Input;
        public int? Human;               // 0: WASD, 1: oklar (yerel)
        public int? NetId;               // LAN misafiri
        public bool IsBot;
        public int Diff;
        public bool HostLocal;           // misafir ekranında: ev sahibinin kedisi

        public float X, Y;
        public Facing Dir = Facing.Down;
        public bool Moving;
        public float Walk;
        public float Speed { get; private set; } = ArenaConst.BaseSpeed;
        public int MaxBombs { get; private set; } = 1;
        public int Range { get; private set; } = 2;
        public int Hp { get; private set; }
        public bool Shield { get; private set; }
        public bool CanKick { get; private set; }
        public CurseType? Curse { get; private set; }
        public float CurseTime { get; private set; }
        public bool Alive { get; private set; } = true;
        public float Inv;                // dokunulmazlık süresi
        public float Dead;               // ölüm animasyonu kalan süre
        public Vector2Int? Slide;        // suda kayma yönü
        public int? TpLock;              // son çıkılan tünel (aynı karede geri ışınlanmasın)

        public int Score;
        public PlayerStats Stats = new();

        // Bot hafızası (referans: tgt, tgtT, think)
        public Vector2Int? BotTarget;
        public float BotTargetT, BotThink;

        // Misafirde yumuşatma hedefi
        public float NetX, NetY;

        public Player(int id, int cat, int acc, string name, Color32 color)
        {
            Id = id; CatIndex = cat; AccIndex = acc; Name = name; Color = color;
        }

        public Vector2Int Cell => new(Mathf.FloorToInt(X), Mathf.FloorToInt(Y));
        public float EffectiveSpeed => Speed * (Curse == CurseType.Yavas ? 0.55f : 1f);

        public bool Overlaps(int c, int r) =>
            X + ArenaConst.Radius > c && X - ArenaConst.Radius < c + 1 && Y + ArenaConst.Radius > r && Y - ArenaConst.Radius < r + 1;

        /// <summary>Tur başı: doğma köşesine koy, güçleri sıfırla.</summary>
        public void ResetForRound(Vector2Int spawn, int hp)
        {
            X = spawn.x + 0.5f; Y = spawn.y + 0.5f; NetX = X; NetY = Y;
            Dir = Facing.Down; Hp = hp; Shield = false; MaxBombs = 1; Range = 2; Speed = ArenaConst.BaseSpeed;
            CanKick = false; Curse = null; CurseTime = 0; Alive = true; Inv = 0; Moving = false; Walk = 0; Dead = 0;
            BotTarget = null; BotTargetT = 0; BotThink = 0; Slide = null; TpLock = null;
        }

        /// <summary>Vuruş: önce kalkan harcanır (1 sn dokunulmazlık), yoksa 1 can gider (1.3 sn). Can 0 → elenir.</summary>
        /// <returns>Vuruş işlendiyse true (dokunulmazken ya da ölüyken false).</returns>
        public bool TakeHit(Player by)
        {
            if (Inv > 0 || !Alive) return false;
            if (Shield)
            {
                Shield = false;
                Inv = 1f;
            }
            else
            {
                Hp--;
                Inv = 1.3f;
                if (Hp <= 0) Kill(by);
            }
            return true;
        }

        /// <summary>Ani ölüm duvarı: kalkan da kurtarmaz.</summary>
        public void Crush()
        {
            Hp = 0;
            Shield = false;
            Kill(null);
        }

        private void Kill(Player by)
        {
            Alive = false;
            Dead = 0.8f;
            Stats.Deaths++;
            if (by != null && by != this) by.Stats.Kills++;
        }

        public void Heal(int maxHp) => Hp = Mathf.Min(Hp + 1, maxHp);
        public void GiveShield() => Shield = true;
        public void GiveKick() => CanKick = true;
        public void AddBomb() => MaxBombs = Mathf.Min(MaxBombs + 1, 6);
        public void AddRange() => Range = Mathf.Min(Range + 1, 7);
        public void AddSpeed() => Speed = Mathf.Min(Speed + ArenaConst.SpeedStep, ArenaConst.MaxSpeed);

        public void ApplyCurse(CurseType type)
        {
            Curse = type;
            CurseTime = 8f;
        }

        /// <summary>Lanet süresini işler; bittiyse true.</summary>
        public bool TickCurse(float dt)
        {
            if (Curse == null) return false;
            CurseTime -= dt;
            if (CurseTime > 0) return false;
            Curse = null;
            return true;
        }

        public void ResetMatchStats()
        {
            Score = 0;
            Stats = new PlayerStats();
        }

        /// <summary>Misafir tarafı: ev sahibinden gelen durumu yazar (oyun kuralı çalıştırmadan).</summary>
        public void ApplyNetState(int hp, bool shield, bool alive, float dead, float inv, CurseType? curse, bool kick,
            int maxBombs, int range, float speed, int score)
        {
            Hp = hp; Shield = shield; Alive = alive; Dead = dead; Inv = inv; Curse = curse; CurseTime = curse != null ? 1 : 0;
            CanKick = kick; MaxBombs = maxBombs; Range = range; Speed = speed; Score = score;
        }
    }

    /// <summary>Bir karede okunan girdi: yön (-1/0/1) ve bomba isteği.</summary>
    public struct InputFrame
    {
        public int Dx, Dy;
        public bool Bomb;
        public static InputFrame None => default;
    }

    /// <summary>
    /// Polimorfizm örneği: klavye, bot ve ağ girdisi aynı arayüzü uygular. Maç hangi kaynaktan geldiğini bilmez.
    /// </summary>
    public interface IInputSource
    {
        InputFrame Read(Player self, Match match, float dt);
    }

    /// <summary>Yumak (bomba). Bırakan ve o an üstünde olanlar hücreden çıkana kadar içinden geçebilir.</summary>
    public sealed class Bomb
    {
        public int C, R;
        public readonly Player Owner;
        public float T;
        public readonly int Range;
        public readonly HashSet<int> Pass = new();
        public bool Exploding;
        public Vector2Int? Slide;
        public float Mv, Spd;
        public bool Conv;

        public Bomb(int c, int r, Player owner, int range, float fuse)
        {
            C = c; R = r; Owner = owner; Range = range; T = fuse;
        }
    }

    /// <summary>Alev hücresi: 'm' merkez, 'h' yatay, 'v' dikey.</summary>
    public sealed class Flame
    {
        public int C, R;
        public float T;
        public char Kind;
        public Player Owner;
    }
}
