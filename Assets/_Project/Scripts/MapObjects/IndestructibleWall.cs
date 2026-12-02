using PatiPatlatma.Interfaces;

namespace PatiPatlatma.MapObjects
{
    /// <summary>Ağır mobilya (koltuk): yolu ve alevi keser, hiçbir patlamadan etkilenmez.</summary>
    public sealed class IndestructibleWall : MapObject
    {
        public override void OnExplosionHit(ExplosionContext context) { }
    }
}
