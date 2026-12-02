using System.Collections.Generic;
using PatiPatlatma.Entities;
using PatiPatlatma.Interfaces;
using UnityEngine;

namespace PatiPatlatma.MapObjects
{
    /// <summary>
    /// Kedi kapısı: eşine bağlıdır. Bir karakter kapının hücresine tamamen vardığında eşine ışınlanır.
    /// Eşine varan karakter, o hücreden çıkana kadar geri gönderilmez (sonsuz gidip gelme olmaz; zaman sayacı gerekmez).
    /// Kapı yolu ve alevi kesmez, patlamadan etkilenmez.
    /// </summary>
    public sealed class PortalTile : MapObject, IStepTrigger
    {
        [SerializeField] private PortalTile partner;

        private readonly HashSet<Character> _pending = new();
        private readonly HashSet<Character> _arrivals = new();
        private readonly List<Character> _buffer = new();

        public PortalTile Partner => partner;

        public override bool BlocksExplosion => false;
        public override bool BlocksMovementFor(IGridOccupant mover) => false;

        public static void Link(PortalTile a, PortalTile b)
        {
            a.partner = b;
            b.partner = a;
        }

        public override void OnExplosionHit(ExplosionContext context) { }

        public void OnEntered(IGridOccupant visitor)
        {
            if (visitor is Character character && !_arrivals.Contains(character)) _pending.Add(character);
        }

        private void Update()
        {
            if (_arrivals.Count > 0) _arrivals.RemoveWhere(c => c == null || c.Position != Position);
            if (_pending.Count == 0) return;

            _buffer.Clear();
            _buffer.AddRange(_pending);
            foreach (var character in _buffer)
            {
                if (character == null || !character.IsAlive || character.Position != Position)
                {
                    _pending.Remove(character); // kapıdan geçmeden ayrıldı
                    continue;
                }

                if (character.IsEntering(Position)) continue; // henüz varmadı: yarı adımda ışınlama görsel sıçrama yapar
                if (TrySend(character)) _pending.Remove(character);
            }
        }

        private bool TrySend(Character character)
        {
            if (partner == null || !Grid.Model.IsWalkable(partner.Position, character)) return false; // eşi kapalı: bekle

            partner._arrivals.Add(character); // Teleport tetikleyiciyi hemen çağırır; önce işaretle
            character.Teleport(partner.Position);
            return true;
        }
    }
}
