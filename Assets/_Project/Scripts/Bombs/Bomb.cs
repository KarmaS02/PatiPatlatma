using System;
using System.Collections.Generic;
using PatiPatlatma.Bombs.Effects;
using PatiPatlatma.Bombs.Patterns;
using PatiPatlatma.Core.Services;
using PatiPatlatma.Data;
using PatiPatlatma.Entities;
using PatiPatlatma.Interfaces;
using UnityEngine;

namespace PatiPatlatma.Bombs
{
    /// <summary>
    /// Tüm bombaların soyut tabanı — Template Method:
    /// <see cref="Arm"/> → (alt sınıfın tetikleme koşulu) → <see cref="Detonate"/> → havuza dönüş.
    /// Detonate alt sınıfta override edilmez; alt sınıflar yalnızca kancaları doldurur:
    /// <see cref="CreatePattern"/> (şekil) ve <see cref="CreateEffect"/> (etki).
    /// </summary>
    public abstract class Bomb : GridEntity, IExplodable
    {
        // Bomba bırakıldığında hücresinde duran karakterler, oradan çıkana kadar bombanın içinden geçebilir.
        private readonly HashSet<IGridOccupant> _passableFor = new();
        private ExplosionService _explosions;

        public BombData Data { get; private set; }
        public Character Owner { get; private set; }
        public int Range { get; private set; }
        public bool HasExploded { get; private set; }

        /// <summary>0..1 görsel aciliyet (fitil ilerlemesi); BombVisual yanıp sönme hızında kullanır.</summary>
        public virtual float Urgency => 0f;

        /// <summary>Bomba patladığında ya da kaldırıldığında BİR KEZ yayılır; sonra abonelikler temizlenir (havuz sızıntısı olmaz).</summary>
        public event Action<Bomb> Finished;

        public override bool BlocksExplosion => true;

        public override bool BlocksMovementFor(IGridOccupant mover) => !_passableFor.Contains(mover);

        public void Arm(BombData data, Character owner, int range)
        {
            Data = data ? data : throw new ArgumentNullException(nameof(data));
            Owner = owner;
            Range = Mathf.Max(1, range);
            HasExploded = false;

            _passableFor.Clear();
            foreach (var occupant in Grid.Model.GetCell(Position).Occupants)
                if (occupant is Character) _passableFor.Add(occupant);

            OnArmed();
        }

        /// <summary>Kanca: alt sınıf sayaçlarını sıfırlar.</summary>
        protected virtual void OnArmed() { }

        protected abstract IExplosionPattern CreatePattern();

        /// <summary>Bomba şimdi patlasaydı yanacak hücreler (AI tehlike haritası için; yan etkisiz).</summary>
        public IReadOnlyList<ExplosionCell> PredictCells() => CreatePattern().GetCells(Grid.Model, Position, Range);

        protected virtual ExplosionEffect CreateEffect() => new DamageEffect(Data.Damage, Data.Visual);

        protected virtual void Update()
        {
            if (_passableFor.Count > 0) _passableFor.RemoveWhere(o => o.Position != Position);
        }

        /// <summary>Şablon metodun sabit akışı. Bir bomba yalnızca bir kez patlar.</summary>
        public void Detonate()
        {
            if (HasExploded) return;
            HasExploded = true;

            var request = new ExplosionRequest(Position, Range, CreatePattern(), CreateEffect(), this);
            Finish(); // önce grid'den çık: kendi patlamasını engellemesin
            Explosions.RequestExplosion(request);
        }

        /// <summary>Zincirleme: başka bir patlama bu bombaya ulaşırsa o da patlar (kuyrukla, rekürsiyonsuz).</summary>
        public void OnExplosionHit(ExplosionContext context) => Detonate();

        private void Finish()
        {
            var handlers = Finished;
            Finished = null;
            handlers?.Invoke(this);
        }

        private ExplosionService Explosions =>
            _explosions != null ? _explosions : (_explosions = ServiceLocator.Get<ExplosionService>());
    }
}
