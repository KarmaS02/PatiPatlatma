using PatiPatlatma.Entities;
using PatiPatlatma.Interfaces;
using UnityEngine;

namespace PatiPatlatma.MapObjects
{
    /// <summary>
    /// Haritaya yerleştirilen sabit nesnelerin soyut tabanı. Patlama sistemi hücredeki her nesneye aynı
    /// <see cref="IExplodable.OnExplosionHit"/> çağrısını yapar; ne olacağına alt sınıf karar verir (polymorphism):
    /// duvar dayanır, kutu kırılır, süt kutusu patlar, kapı etkilenmez.
    /// </summary>
    public abstract class MapObject : GridEntity, IExplodable
    {
        public bool IsRemoved { get; private set; }

        public override bool BlocksExplosion => true;
        public override bool BlocksMovementFor(IGridOccupant mover) => true;

        public abstract void OnExplosionHit(ExplosionContext context);

        /// <summary>Nesneyi grid'den hemen çıkarır (yol ve alev serbest kalır), görseli kısa süre sonra yok eder.</summary>
        protected void Remove(float visualLifetime = 0f)
        {
            if (IsRemoved) return;
            IsRemoved = true;
            enabled = false; // GridEntity.OnDisable kaydı siler
            Destroy(gameObject, visualLifetime);
        }
    }
}
