using System;
using System.Collections.Generic;

namespace PatiPatlatma.Arena
{
    /// <summary>
    /// Kutudan düşen güçlendirme (kalıtım + polimorfizm örneği): her alt sınıf <see cref="Apply"/>'ı farklı uygular.
    /// Düştüğü patlamanın alevi bitene kadar (Wait) alınamaz ve yanmaz.
    /// </summary>
    public abstract class PowerUp
    {
        public int C, R;
        public float Wait = ArenaConst.FlameTime;

        protected PowerUp(int c, int r) { C = c; R = r; }

        public abstract void Apply(Player p, MatchRules rules);
        public abstract string Icon { get; }
        public virtual bool Bad => false;
    }

    public sealed class BombUp : PowerUp
    {
        public BombUp(int c, int r) : base(c, r) { }
        public override string Icon => "yarn";
        public override void Apply(Player p, MatchRules rules) => p.AddBomb();
    }

    public sealed class RangeUp : PowerUp
    {
        public RangeUp(int c, int r) : base(c, r) { }
        public override string Icon => "range";
        public override void Apply(Player p, MatchRules rules) => p.AddRange();
    }

    public sealed class SpeedUp : PowerUp
    {
        public SpeedUp(int c, int r) : base(c, r) { }
        public override string Icon => "fish";
        public override void Apply(Player p, MatchRules rules) => p.AddSpeed();
    }

    /// <summary>+1 can; kural canını aşmaz.</summary>
    public sealed class Heal : PowerUp
    {
        public Heal(int c, int r) : base(c, r) { }
        public override string Icon => "heart";
        public override void Apply(Player p, MatchRules rules) => p.Heal(rules.Hp);
    }

    /// <summary>Tek vuruşluk kalkan; birikmez.</summary>
    public sealed class Shield : PowerUp
    {
        public Shield(int c, int r) : base(c, r) { }
        public override string Icon => "shield";
        public override void Apply(Player p, MatchRules rules) => p.GiveShield();
    }

    public sealed class Kick : PowerUp
    {
        public Kick(int c, int r) : base(c, r) { }
        public override string Icon => "kick";
        public override void Apply(Player p, MatchRules rules) => p.GiveKick();
    }

    /// <summary>Lanetli tüy yumağı: 8 sn rastgele lanet (ters yön, uyuşukluk, yumak yok, hapşırık).</summary>
    public sealed class Curse : PowerUp
    {
        private static readonly CurseType[] Types = { CurseType.Ters, CurseType.Yavas, CurseType.Yasak, CurseType.Otomatik };

        public Curse(int c, int r) : base(c, r) { }
        public override string Icon => "curse";
        public override bool Bad => true;
        public override void Apply(Player p, MatchRules rules) => p.ApplyCurse(Rng.Pick(Types));

        public static string Label(CurseType t) => t switch
        {
            CurseType.Ters => "Ters yön",
            CurseType.Yavas => "Uyuşukluk",
            CurseType.Yasak => "Yumak yok",
            _ => "Hapşırık",
        };
    }

    /// <summary>Düşme tablosu (referans: DROPS ağırlıkları). Lanet kurallardan kapatılabilir.</summary>
    public static class PowerUpDrops
    {
        private static readonly (Func<int, int, PowerUp> make, int weight, bool curse)[] Table =
        {
            ((c, r) => new BombUp(c, r), 22, false),
            ((c, r) => new RangeUp(c, r), 22, false),
            ((c, r) => new SpeedUp(c, r), 15, false),
            ((c, r) => new Heal(c, r), 11, false),
            ((c, r) => new Shield(c, r), 10, false),
            ((c, r) => new Kick(c, r), 10, false),
            ((c, r) => new Curse(c, r), 8, true),
        };

        public static PowerUp Random(int c, int r, MatchRules rules)
        {
            var list = new List<(Func<int, int, PowerUp> make, int weight, bool curse)>();
            int total = 0;
            foreach (var e in Table)
            {
                if (e.curse && !rules.Curse) continue;
                list.Add(e);
                total += e.weight;
            }

            float x = Rng.Value * total;
            foreach (var e in list)
                if ((x -= e.weight) < 0) return e.make(c, r);
            return new BombUp(c, r);
        }
    }

    /// <summary>Misafir tarafında çizim için güçlendirme görüntüsü (kuralı yok, sadece ikon).</summary>
    public sealed class RemotePowerUp : PowerUp
    {
        private readonly string _icon;
        private readonly bool _bad;

        public RemotePowerUp(int c, int r, string icon, bool bad) : base(c, r)
        {
            _icon = icon; _bad = bad; Wait = 0;
        }

        public override string Icon => _icon;
        public override bool Bad => _bad;
        public override void Apply(Player p, MatchRules rules) { }
    }
}
