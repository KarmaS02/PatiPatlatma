using PatiPatlatma.Grid;

namespace PatiPatlatma.Bombs
{
    /// <summary>Patlamanın görsel teması (alev, buz, lazer).</summary>
    public enum ExplosionVisual
    {
        Fire,
        Ice,
        Laser,
    }

    /// <summary>Hücredeki patlama parçası: merkez, kol veya uç (görsel seçimi için).</summary>
    public enum ExplosionSegment
    {
        Center,
        Arm,
        End,
    }

    /// <summary>Pattern'in ürettiği tek hücre.</summary>
    public readonly struct ExplosionCell
    {
        public readonly GridPosition Position;
        public readonly ExplosionSegment Segment;
        public readonly Direction Direction;

        public ExplosionCell(GridPosition position, ExplosionSegment segment, Direction direction)
        {
            Position = position;
            Segment = segment;
            Direction = direction;
        }

        public override string ToString() => $"{Position} {Segment} {Direction}";
    }
}
