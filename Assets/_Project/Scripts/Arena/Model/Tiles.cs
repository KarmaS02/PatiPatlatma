using UnityEngine;

namespace PatiPatlatma.Arena
{
    /// <summary>
    /// Haritadaki engel karosu (kalıtım örneği). Boş zemin karo nesnesi taşımaz (null).
    /// Kod: ağ ve tehlike hesabı için 0 boş, 1 duvar, 2 kutu (referanstaki grid değerleri).
    /// </summary>
    public abstract class Tile
    {
        public abstract int Code { get; }
        public virtual bool StopsFlame => true;
    }

    /// <summary>Kırılmaz duvar: patlamayı o yönde durdurur, ani ölümde de oluşur.</summary>
    public sealed class Wall : Tile
    {
        public static readonly Wall Instance = new();
        public override int Code => 1;
    }

    /// <summary>Karton kutu: patlamada kırılır, alevi o yönde durdurur; içinden güçlendirme düşebilir.</summary>
    public sealed class Crate : Tile
    {
        public static readonly Crate Instance = new();
        public override int Code => 2;
    }

    /// <summary>Zemindeki özel karo (arena mekaniği). Üstünde yürünür; davranış alt sınıfa göre değişir.</summary>
    public abstract class FloorSpecial
    {
        /// <summary>Düzen dizesindeki karakter ('w', 'A', '>' ...).</summary>
        public abstract char Symbol { get; }
        /// <summary>Üstüne yumak bırakılabilir mi.</summary>
        public virtual bool AllowsBomb => true;
    }

    /// <summary>Mutfak suyu: üstündeki kedi bir şeye çarpana kadar 1.35 kat hızla kayar.</summary>
    public sealed class Water : FloorSpecial
    {
        public static readonly Water Instance = new();
        public override char Symbol => 'w';
    }

    /// <summary>Bahçe tüneli: aynı harfli öbür tünele ışınlar; tünele yumak bırakılmaz.</summary>
    public sealed class Tunnel : FloorSpecial
    {
        private readonly char _letter;
        public Tunnel(char letter) => _letter = letter;
        public override char Symbol => _letter;
        public override bool AllowsBomb => false;
    }

    /// <summary>Çamaşırhane bandı: kediyi 1.7, yumağı 2.2 kare/sn ok yönünde taşır.</summary>
    public sealed class Conveyor : FloorSpecial
    {
        private readonly char _arrow;
        public Conveyor(char arrow)
        {
            _arrow = arrow;
            ArenaConst.ConveyorDir(arrow, out var d);
            Dir = d;
        }

        public override char Symbol => _arrow;
        public Vector2Int Dir { get; }
    }

    public static class FloorSpecials
    {
        public static FloorSpecial FromSymbol(char ch) => ch switch
        {
            'w' => Water.Instance,
            'A' or 'B' => new Tunnel(ch),
            '>' or '<' or '^' or 'v' => new Conveyor(ch),
            _ => null,
        };
    }
}
